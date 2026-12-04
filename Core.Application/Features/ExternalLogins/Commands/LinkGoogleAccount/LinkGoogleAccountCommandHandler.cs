using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.ExternalLogins.Commands.LinkGoogleAccount;

public sealed class LinkGoogleAccountCommandHandler(
    ICallerContextService callerContextService,
    IGoogleTokenValidator tokenValidator,
    IUserRepository userRepository,
    IExternalLoginRepository externalLoginRepository,
    IPasswordHasher passwordHasher,
    IActivityLogService activityLogService,
    ILogger<LinkGoogleAccountCommandHandler> logger) : IRequestHandler<LinkGoogleAccountCommand, Result<ExternalLoginDto>>
{
    public async Task<Result<ExternalLoginDto>> Handle(LinkGoogleAccountCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ExternalLoginDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.IsApiKey)
            return Result<ExternalLoginDto>.Failure(Error.Forbidden("ExternalLogin.NotAllowedForApiKey", "An API key cannot link a sign-in method."));

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result<ExternalLoginDto>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var validated = await tokenValidator.ValidateAsync(request.IdToken, request.Nonce, cancellationToken);
        if (!validated.IsSuccess)
            return Result<ExternalLoginDto>.Failure(validated.Error);
        var identity = validated.Value!;

        if (!identity.EmailVerified || string.IsNullOrWhiteSpace(identity.Email))
        {
            return Result<ExternalLoginDto>.Failure(Error.Forbidden(
                "Auth.ExternalEmailUnverified",
                "Google has not verified this email address, so this Google account cannot be connected."));
        }

        if (await externalLoginRepository.GetByUserAndProviderAsync(user.Id, identity.Provider, cancellationToken) is not null)
        {
            return Result<ExternalLoginDto>.Failure(Error.Conflict(
                "ExternalLogin.ProviderAlreadyLinked",
                "A Google account is already connected. Disconnect it first to connect another."));
        }

        var owner = await externalLoginRepository.GetByProviderSubjectAsync(identity.Provider, identity.Subject, cancellationToken);
        if (owner is not null)
        {
            return Result<ExternalLoginDto>.Failure(Error.Conflict(
                "ExternalLogin.AlreadyLinked",
                "This Google account is already connected to an account."));
        }

        // Same mailbox: the verified Google email proves it. Another mailbox: the person must also know this
        // account's password, so a hijacked session alone can never attach someone else's Google account.
        var sameEmail = user.Email is not null && string.Equals(user.Email, identity.Email, StringComparison.OrdinalIgnoreCase);
        if (!sameEmail)
        {
            if (!user.HasLocalPassword)
            {
                return Result<ExternalLoginDto>.Failure(Error.Forbidden(
                    "ExternalLogin.EmailMismatch",
                    "This Google account has a different email address than your account."));
            }

            if (string.IsNullOrEmpty(request.CurrentPassword))
            {
                return Result<ExternalLoginDto>.Failure(Error.Forbidden(
                    "ExternalLogin.PasswordRequired",
                    "This Google account has a different email address than your account. Confirm your password to connect it."));
            }

            if (!passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
            {
                logger.LogWarning("Link Google refused for UserId={UserId} — incorrect password", user.Id);
                return Result<ExternalLoginDto>.Failure(Error.Unauthorized("Auth.InvalidCredentials", "Current password is incorrect."));
            }
        }

        var link = new ExternalLogin
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Provider = identity.Provider,
            Subject = identity.Subject,
            Email = identity.Email,
        };
        externalLoginRepository.Add(link);
        var saved = await externalLoginRepository.SaveChangesAsLinkResultAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<ExternalLoginDto>.Failure(saved.Error);

        logger.LogInformation("External login linked — UserId={UserId} Provider={Provider}", user.Id, identity.Provider);

        await activityLogService.LogAsync(
            userId: user.Id,
            workspaceId: caller.WorkspaceId,
            entityType: "ExternalLogin",
            entityId: user.Id,
            action: "Linked",
            metadata: JsonSerializer.Serialize(new { provider = identity.Provider, via = "settings", sameEmail }),
            cancellationToken: cancellationToken);

        return Result<ExternalLoginDto>.Success(new ExternalLoginDto(link.Provider, link.Email, link.CreatedAt == default ? DateTimeOffset.UtcNow : link.CreatedAt));
    }
}
