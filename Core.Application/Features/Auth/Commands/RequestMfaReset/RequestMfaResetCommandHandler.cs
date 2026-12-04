using System.Security.Cryptography;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Features.Auth.Commands.ForgotPassword;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.RequestMfaReset;

public sealed class RequestMfaResetCommandHandler(
    IUserRepository userRepository,
    IMfaResetRequestRepository requests,
    ITokenHasher tokenHasher,
    IEmailSender emailSender,
    IEmailServiceHealth emailHealth,
    ISecurityAlertDispatcher securityAlertDispatcher,
    IActivityLogService activityLogService,
    IOptions<MfaResetOptions> options,
    IOptions<EmailOptions> emailOptions,
    IOptions<AppUrlOptions> appUrlOptions,
    ILogger<RequestMfaResetCommandHandler> logger) : IRequestHandler<RequestMfaResetCommand, Result>
{
    public async Task<Result> Handle(RequestMfaResetCommand request, CancellationToken cancellationToken)
    {
        var found = await ForgotPasswordCommandHandler.FindAsync(userRepository, request.Identifier!, cancellationToken);

        // Same answer for every refusal below: nothing tells the caller whether the account exists, has MFA, has a verified
        // email or is a platform admin. The reason is only in the server log.
        var refusal = Eligibility(found);
        if (refusal is not null)
        {
            logger.LogInformation("MFA reset request ignored — {Reason}", refusal);
            return Result.Success();
        }
        var user = found!;

        if (await requests.GetOpenForUserAsync(user.Id, cancellationToken) is not null)
        {
            logger.LogInformation("MFA reset request ignored — one is already pending. UserId={UserId}", user.Id);
            return Result.Success();
        }

        var now = DateTimeOffset.UtcNow;
        if (await requests.CountSinceAsync(user.Id, now.AddHours(-24), cancellationToken) >= Math.Max(1, options.Value.MaxRequestsPerDay))
        {
            logger.LogInformation("MFA reset request ignored — daily limit reached. UserId={UserId}", user.Id);
            return Result.Success();
        }

        // 32 random bytes, base64url so it is safe in a link. Only its hash is stored.
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var entity = new MfaResetRequest
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CancelTokenHash = tokenHasher.Hash(rawToken),
            Status = MfaResetRequestStatus.Pending,
            CompletesAt = now + options.Value.Delay,
        };
        if (!await requests.TryAddAsync(entity, cancellationToken))
        {
            logger.LogInformation("MFA reset request ignored — a concurrent request won. UserId={UserId}", user.Id);
            return Result.Success();
        }

        // The reset must never run without the owner having been told, so a failed notice cancels the request.
        var cancelUrl = $"{appUrlOptions.Value.FrontendBaseUrl.TrimEnd('/')}/mfa-reset/cancel?token={Uri.EscapeDataString(rawToken)}";
        var content = MfaResetEmail.Build(cancelUrl, entity.CompletesAt, emailOptions.Value);
        try
        {
            await emailSender.SendAsync(user.Email!, content.Subject, content.Html, content.Text, cancellationToken);
            emailHealth.RecordSuccess();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (emailHealth.RecordFailure())
                logger.LogError(ex,
                    "ALERT: email sending failed {Threshold} times in a row (MFA reset notice)",
                    IEmailServiceHealth.Threshold);
            else
                logger.LogWarning(ex, "MFA reset notice could not be sent; the request is dropped. UserId={UserId}", user.Id);
            await requests.TryCancelAsync(entity.Id, DateTimeOffset.UtcNow, "email-failed", cancellationToken);
            return Result.Success();
        }

        await activityLogService.LogAsync(
            userId: user.Id,
            workspaceId: null,
            entityType: "User",
            entityId: user.Id,
            action: "MfaResetRequested",
            metadata: JsonSerializer.Serialize(new { requestId = entity.Id, completesAt = entity.CompletesAt }),
            cancellationToken: cancellationToken);

        await securityAlertDispatcher.NotifyAsync(user.Id, SecurityAlertType.MfaResetRequested, cancellationToken);

        logger.LogWarning("MFA reset requested — UserId={UserId} CompletesAt={CompletesAt}", user.Id, entity.CompletesAt);
        return Result.Success();
    }

    /// <summary>Why this account may not use the self-service reset, or null when it may.</summary>
    private static string? Eligibility(User? user)
    {
        if (user is null) return "unknown account";
        if (user.IsDeleted || !user.IsActive) return "inactive account";
        if (string.IsNullOrWhiteSpace(user.Email)) return "account without an email address";
        if (!user.EmailVerified) return "email address not verified";
        // The platform admin's own MFA is never reset through the API (owner's direct database access instead).
        if (user.IsPlatformAdmin) return "platform admin";
        if (!user.Mfa.HasAnyMethodEnabled) return "no MFA method to reset";
        return null;
    }
}
