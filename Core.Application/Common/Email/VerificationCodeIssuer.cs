using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Limits;
using Core.Application.Common.Options;
using Core.Domain.Identity;

namespace Core.Application.Common.Email;

/// <summary>
/// Issues the one-time email-verification code (S9): 6 digits, hashed with the user id so equal
/// codes of different users never collide on the unique hash index, valid
/// <see cref="ExpiresMinutes"/> minutes, sent through the shared one-time-code template.
/// A new code retires every open one of the same user.
/// </summary>
public interface IVerificationCodeIssuer
{
    /// <param name="user">A saved user with a non-empty email.</param>
    /// <param name="enforceCooldown">True for "resend code": at most one per <see cref="VerificationCodeIssuer.CooldownSeconds"/> seconds.</param>
    Task<Result> IssueAsync(User user, bool enforceCooldown, CancellationToken cancellationToken);
}

public sealed class VerificationCodeIssuer(
    ITokenHasher tokenHasher,
    IEmailVerificationTokenRepository tokens,
    IEmailSender emailSender,
    IEmailServiceHealth health,
    IChannelLimitsProvider limitsProvider,
    IOptions<EmailOptions> emailOptions,
    IOptions<AppUrlOptions> appUrlOptions,
    ILogger<VerificationCodeIssuer> logger) : IVerificationCodeIssuer
{
    public const int ExpiresMinutes = 15;
    /// <summary>Defaults; the platform admin overrides them on the Integrations page (<see cref="IChannelLimitsProvider"/>).</summary>
    public const int CooldownSeconds = 60;
    public const int MaxPerHour = 5;

    /// <summary>The value stored/compared for a code: user-scoped so it is never guessable across users.</summary>
    public static string CodeKey(Guid userId, string code) => $"{userId:N}:{code}";

    public async Task<Result> IssueAsync(User user, bool enforceCooldown, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
            return Result.Failure(Error.Conflict("Email.NotSet", "This account has no email address to verify."));

        var now = DateTimeOffset.UtcNow;
        var sinceHour = await tokens.CountCodesSinceAsync(user.Id, now.AddHours(-1), cancellationToken);
        var limits = await limitsProvider.GetEmailAsync(cancellationToken);
        if (sinceHour >= limits.MaxCodesPerHour)
            return Result.Failure(Error.Conflict("Email.TooManyCodes", "Too many codes were requested. Try again later."));

        if (enforceCooldown)
        {
            var latest = await tokens.GetLatestCodeForUserAsync(user.Id, cancellationToken);
            if (latest is not null && latest.CreatedAt > now - limits.VerificationCooldown)
                return Result.Failure(Error.Conflict("Email.ResendTooSoon", "Wait a moment before requesting another code."));
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        var built = CodeEmail.Build(
            CodeEmailKind.VerifyEmail, code, ExpiresMinutes, now.Year,
            emailOptions.Value, appUrlOptions.Value, user.FirstName);
        if (!built.IsSuccess)
        {
            logger.LogError("Verification email could not be built — {Code}", built.Error.Code);
            return Result.Failure(built.Error);
        }

        await tokens.ConsumeOpenForUserAsync(user.Id, cancellationToken);
        tokens.Add(new EmailVerificationToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenHasher.Hash(CodeKey(user.Id, code)),
            ExpiresAt = now.AddMinutes(ExpiresMinutes),
            IsCode = true,
        });
        await tokens.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendTemplateAsync(user.Email, built.Value!, cancellationToken);
            health.RecordSuccess();
            return Result.Success();
        }
        catch (Exception ex)
        {
            // Provider detail stays in server logs; the caller gets a generic failure.
            if (health.RecordFailure())
                logger.LogError(ex,
                    "ALERT: email sending failed {Threshold} times in a row — the email verification gate is suspended until a send succeeds",
                    IEmailServiceHealth.Threshold);
            else
                logger.LogWarning(ex, "Verification email send failed — UserId={UserId}", user.Id);
            return Result.Failure(Error.Failure("Email.SendFailed", "The verification email could not be sent. Try again later."));
        }
    }
}
