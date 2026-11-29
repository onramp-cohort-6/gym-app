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
/// Issues the one-time password-reset code (S10): 6 digits, hashed with the user id, valid
/// <see cref="ExpiresMinutes"/> minutes, sent through the shared one-time-code template. A new code
/// retires every open one; 60 s cooldown and at most <see cref="MaxPerHour"/> codes per hour.
/// </summary>
public interface IPasswordResetCodeIssuer
{
    Task<Result> IssueAsync(User user, CancellationToken cancellationToken);
}

public sealed class PasswordResetCodeIssuer(
    ITokenHasher tokenHasher,
    IPasswordResetCodeRepository codes,
    IEmailSender emailSender,
    IEmailServiceHealth health,
    IChannelLimitsProvider limitsProvider,
    IOptions<EmailOptions> emailOptions,
    IOptions<AppUrlOptions> appUrlOptions,
    ILogger<PasswordResetCodeIssuer> logger) : IPasswordResetCodeIssuer
{
    public const int ExpiresMinutes = 15;
    public const int CooldownSeconds = 60;
    public const int MaxPerHour = 5;

    /// <summary>The value stored/compared for a code: user-scoped so equal codes never collide or leak across users.</summary>
    public static string CodeKey(Guid userId, string code) => $"reset:{userId:N}:{code}";

    public async Task<Result> IssueAsync(User user, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
            return Result.Failure(Error.Conflict("Email.NotSet", "This account has no email address."));

        var now = DateTimeOffset.UtcNow;
        var limits = await limitsProvider.GetEmailAsync(cancellationToken);
        if (await codes.CountSinceAsync(user.Id, now.AddHours(-1), cancellationToken) >= limits.MaxCodesPerHour)
            return Result.Failure(Error.Conflict("Email.TooManyCodes", "Too many codes were requested."));

        var latest = await codes.GetLatestForUserAsync(user.Id, cancellationToken);
        if (latest is not null && latest.CreatedAt > now - limits.PasswordResetCooldown)
            return Result.Failure(Error.Conflict("Email.ResendTooSoon", "A code was just sent."));

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        var built = CodeEmail.Build(
            CodeEmailKind.ResetPassword, code, ExpiresMinutes, now.Year,
            emailOptions.Value, appUrlOptions.Value, user.FirstName);
        if (!built.IsSuccess)
        {
            logger.LogError("Password reset email could not be built — {Code}", built.Error.Code);
            return Result.Failure(built.Error);
        }

        await codes.ConsumeOpenForUserAsync(user.Id, cancellationToken);
        codes.Add(new PasswordResetCode
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CodeHash = tokenHasher.Hash(CodeKey(user.Id, code)),
            ExpiresAt = now.AddMinutes(ExpiresMinutes),
        });
        await codes.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendTemplateAsync(user.Email, built.Value!, cancellationToken);
            health.RecordSuccess();
            return Result.Success();
        }
        catch (Exception ex)
        {
            if (health.RecordFailure())
                logger.LogError(ex,
                    "ALERT: email sending failed {Threshold} times in a row — the email verification gate is suspended until a send succeeds",
                    IEmailServiceHealth.Threshold);
            else
                logger.LogWarning(ex, "Password reset email send failed — UserId={UserId}", user.Id);
            return Result.Failure(Error.Failure("Email.SendFailed", "The email could not be sent."));
        }
    }
}
