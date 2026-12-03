using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Limits;
using Core.Application.Common.Notifications;
using Core.Domain.Identity;

namespace Core.Application.Common.Phone;

/// <summary>
/// Issues the SMS confirmation code for one phone number (Phase 6), with the same shape as the email verification code: 6 digits
/// (<see cref="RandomNumberGenerator"/>), stored only as a hash scoped to the number, valid <see cref="ExpiresMinutes"/> minutes,
/// a new code retires every open one of that number. Sending is limited by the Twilio integration's configurable SMS cooldown and
/// per-hour cap (<see cref="IChannelLimitsProvider"/>), counted over the user's numbers together.
/// </summary>
public interface IPhoneVerificationCodeIssuer
{
    Task<Result> IssueAsync(Guid userId, PhoneNumber phone, CancellationToken cancellationToken);
}

public sealed class PhoneVerificationCodeIssuer(
    ITokenHasher tokenHasher,
    IPhoneVerificationCodeRepository codes,
    ISmsSender smsSender,
    IChannelLimitsProvider limitsProvider,
    ILogger<PhoneVerificationCodeIssuer> logger) : IPhoneVerificationCodeIssuer
{
    public const int ExpiresMinutes = 10;

    /// <summary>The value stored/compared for a code: scoped to the number so it is never guessable across numbers or users.</summary>
    public static string CodeKey(Guid phoneNumberId, string code) => $"{phoneNumberId:N}:{code}";

    public async Task<Result> IssueAsync(Guid userId, PhoneNumber phone, CancellationToken cancellationToken)
    {
        if (!PhoneNumberRules.TryGetE164(phone, out var to))
            return Result.Failure(Error.Validation(
                "Phone.InvalidNumber", "Enter the number with its country code (for example +15551234567) before confirming it."));

        var now = DateTimeOffset.UtcNow;
        var limits = await limitsProvider.GetMessagingAsync(cancellationToken);
        if (await codes.CountSinceAsync(userId, now.AddHours(-1), cancellationToken) >= limits.MaxMessagesPerHour)
            return Result.Failure(Error.Conflict("Phone.TooManyCodes", "Too many codes were requested. Try again later."));

        var latest = await codes.GetLatestForPhoneAsync(phone.Id, cancellationToken);
        if (limits.SmsCooldown > TimeSpan.Zero && latest is not null && latest.CreatedAt > now - limits.SmsCooldown)
            return Result.Failure(Error.Conflict("Phone.ResendTooSoon", "Wait a moment before requesting another code."));

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        await codes.ConsumeOpenForPhoneAsync(phone.Id, cancellationToken);
        codes.Add(new PhoneVerificationCode
        {
            Id = Guid.NewGuid(),
            PhoneNumberId = phone.Id,
            UserId = userId,
            CodeHash = tokenHasher.Hash(CodeKey(phone.Id, code)),
            ExpiresAt = now.AddMinutes(ExpiresMinutes),
        });
        await codes.SaveChangesAsync(cancellationToken);

        try
        {
            await smsSender.SendAsync(to, $"Your verification code is: {code}\nIt expires in {ExpiresMinutes} minutes.", cancellationToken);
            return Result.Success();
        }
        catch (SmsSendException ex) when (!ex.IsTransient)
        {
            logger.LogWarning("Phone confirmation SMS refused — UserId={UserId} To={To} Code={ProviderCode}",
                userId, WhatsAppAddress.Mask(to), ex.ProviderCode ?? "(none)");
            return Result.Failure(Error.Validation(
                "Phone.NotReachable", "A text message could not be sent to this number. Check the number and try again."));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Provider detail stays in the server log (type only); the caller gets a generic failure.
            logger.LogWarning("Phone confirmation SMS failed — UserId={UserId} To={To} Error={Error}",
                userId, WhatsAppAddress.Mask(to), ex.GetType().Name);
            return Result.Failure(Error.Failure("Phone.SendFailed", "The code could not be sent. Try again later."));
        }
    }
}
