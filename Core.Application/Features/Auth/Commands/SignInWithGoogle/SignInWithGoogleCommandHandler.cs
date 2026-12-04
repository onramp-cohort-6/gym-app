using System.Security.Cryptography;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.SignInWithGoogle;

/// <summary>
/// The one place a Google ID token becomes a session. Order of decisions (each is a hard stop):
/// <list type="number">
/// <item>The token is validated by <see cref="IGoogleTokenValidator"/> (signature, issuer, audience, expiry, nonce).</item>
/// <item>A known (provider, <c>sub</c>) link signs that user in; the email in the token is irrelevant.</item>
/// <item>Otherwise the token's email MUST be verified by Google. An unverified email never links and never creates.</item>
/// <item>An existing account with that email is linked only when ITS email is verified too (otherwise a pre-registered,
/// unverified account would be handed to whoever holds the mailbox later) and the account is an ordinary one: a platform
/// admin or support user is never auto-linked, they link from account settings while signed in.</item>
/// <item>No account: a new one is created (Personal workspace, like registration) while sign-up is open.</item>
/// <item>From here on it is a normal login: inactive/locked accounts are refused, MFA is enforced (a challenge token is
/// returned, never a session), then the same token pair as <c>POST /auth/login</c> is issued.</item>
/// </list>
/// </summary>
public sealed class SignInWithGoogleCommandHandler(
    IGoogleTokenValidator tokenValidator,
    IExternalLoginRepository externalLoginRepository,
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IPasswordHasher passwordHasher,
    IFeatureGate featureGate,
    IOrganisationPolicy policy,
    IMfaChallengeTokenService mfaChallengeTokenService,
    ITokenIssuanceService tokenIssuanceService,
    IRefreshTokenRepository refreshTokenRepository,
    ISessionWorkspaceResolver sessionWorkspaceResolver,
    ICurrentUserService currentUserService,
    INewDeviceLoginAlerter newDeviceLoginAlerter,
    IActivityLogService activityLogService,
    ILogger<SignInWithGoogleCommandHandler> logger) : IRequestHandler<SignInWithGoogleCommand, Result<AuthTokenResponse>>
{
    public async Task<Result<AuthTokenResponse>> Handle(SignInWithGoogleCommand request, CancellationToken cancellationToken)
    {
        // The platform's "Social sign-in" feature switch (the capability, i.e. a configured client id, was already
        // checked by CapabilityBehavior). Platform level only: the caller is anonymous, there is no organisation yet.
        if (!await featureGate.IsPlatformEnabledAsync(FeatureRegistry.Keys.SocialLogin, cancellationToken))
        {
            return Result<AuthTokenResponse>.Failure(Error.Forbidden(
                "Feature.Disabled", "This feature is not available because it has been switched off."));
        }

        var validated = await tokenValidator.ValidateAsync(request.IdToken, request.Nonce, cancellationToken);
        if (!validated.IsSuccess)
            return Result<AuthTokenResponse>.Failure(validated.Error);
        var identity = validated.Value!;

        User user;
        string linkedVia;
        var link = await externalLoginRepository.GetByProviderSubjectAsync(identity.Provider, identity.Subject, cancellationToken);
        if (link is not null)
        {
            var linkedUser = await userRepository.GetByIdWithRoleAsync(link.UserId, cancellationToken);
            if (linkedUser is null || linkedUser.IsDeleted)
                return Failed("link points at a missing or deleted account");
            user = linkedUser;
            linkedVia = "existing";
        }
        else
        {
            if (!identity.EmailVerified || string.IsNullOrWhiteSpace(identity.Email))
            {
                logger.LogWarning("Google sign-in refused — the provider has not verified the email");
                return Result<AuthTokenResponse>.Failure(Error.Forbidden(
                    "Auth.ExternalEmailUnverified",
                    "Google has not verified this email address, so it cannot be used to sign in."));
            }

            var existing = await userRepository.GetByEmailWithRoleAsync(identity.Email, cancellationToken);
            if (existing is not null)
            {
                var refused = CheckAutoLink(existing);
                if (refused is not null)
                    return Result<AuthTokenResponse>.Failure(refused);

                if (await externalLoginRepository.GetByUserAndProviderAsync(existing.Id, identity.Provider, cancellationToken) is not null)
                {
                    // The account is already tied to a DIFFERENT Google identity: never silently swap it.
                    logger.LogWarning("Google sign-in refused — UserId={UserId} is already linked to another Google account", existing.Id);
                    return Result<AuthTokenResponse>.Failure(Error.Conflict(
                        "Auth.ExternalAccountExists",
                        "This email belongs to an account that is linked to a different Google account."));
                }

                var added = await AddLinkAsync(existing, identity, "auto", cancellationToken);
                if (!added.IsSuccess)
                    return Result<AuthTokenResponse>.Failure(added.Error);
                user = existing;
                linkedVia = "auto";
            }
            else
            {
                // No live account. A SOFT-DELETED one still owns the email (unique index): refuse instead of crashing.
                if (await userRepository.ExistsByEmailAsync(identity.Email, cancellationToken))
                {
                    return Result<AuthTokenResponse>.Failure(Error.Conflict(
                        "Auth.ExternalAccountExists",
                        "An account with this email already exists. Contact your administrator."));
                }

                var created = await CreateAccountAsync(identity, cancellationToken);
                if (!created.IsSuccess)
                    return Result<AuthTokenResponse>.Failure(created.Error);
                user = created.Value!;
                linkedVia = "created";
            }
        }

        // From here on: a normal login. Same refusals as the password path, same MFA, same issuance.
        if (user.IsLockedOut)
            return Failed("account is locked");

        if (!user.IsActive)
        {
            logger.LogWarning("Google sign-in refused — UserId={UserId} is deactivated", user.Id);
            return Result<AuthTokenResponse>.Failure(Error.Forbidden(
                "Auth.AccountDeactivated",
                "Your account has been deactivated. Contact your administrator."));
        }

        var sessionMembership = await sessionWorkspaceResolver.ResolveAsync(user, user.LastWorkspaceId, cancellationToken);
        if (sessionMembership is null)
        {
            var hasMemberships = await workspaceMembershipRepository.ExistsForUserAsync(user.Id, cancellationToken);
            return Result<AuthTokenResponse>.Failure(hasMemberships
                ? Error.Forbidden("Auth.WorkspaceDeactivated", "Your workspace has been deactivated. Contact your administrator.")
                : Error.Forbidden("Auth.NoUsableWorkspace", "You are not a member of any workspace. Contact your administrator."));
        }

        // MFA is never bypassed: the Google proof replaces only the password, the second factor still applies.
        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        var enabledChannels = snapshot.MfaFeatureEnabled ? GetEnabledChannels(user) : [];
        var availableChannels = enabledChannels.Where(snapshot.MfaChannels.Contains).ToList();
        if (availableChannels.Count > 0)
        {
            logger.LogInformation(
                "Google identity verified, MFA challenge issued — UserId={UserId} Channels={Channels}",
                user.Id, string.Join(',', availableChannels));
            var preferred = availableChannels.Contains(user.Mfa.PreferredMfaChannel) ? user.Mfa.PreferredMfaChannel : availableChannels[0];
            var challengeToken = mfaChallengeTokenService.GenerateChallengeToken(user.Id, availableChannels, preferred);
            return Result<AuthTokenResponse>.Success(new AuthTokenResponse(
                string.Empty, string.Empty,
                RequiresMfa: true,
                MfaChallengeToken: challengeToken,
                AvailableChannels: availableChannels,
                PreferredChannel: preferred));
        }

        // Decision #7: alert (never refuse) when this client family is new to the account; before the new row exists.
        await newDeviceLoginAlerter.CheckAsync(
            user.Id, sessionMembership.WorkspaceId, currentUserService.UserAgent, cancellationToken);

        var response = await tokenIssuanceService.IssueAsync(
            user,
            sessionMembership.WorkspaceId,
            ipAddress: currentUserService.IpAddress,
            userAgent: currentUserService.UserAgent,
            cancellationToken: cancellationToken);
        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User logged in with Google — UserId={UserId} Link={Link}", user.Id, linkedVia);

        await activityLogService.LogAsync(
            userId: user.Id,
            workspaceId: sessionMembership.WorkspaceId,
            entityType: "Auth",
            entityId: Guid.Empty,
            action: "LoggedIn",
            metadata: JsonSerializer.Serialize(new { via = "Google", link = linkedVia }),
            cancellationToken: cancellationToken);

        return Result<AuthTokenResponse>.Success(response);
    }

    /// <summary>The reason an existing account may NOT be linked by email, or <c>null</c> when it may.</summary>
    private Error? CheckAutoLink(User existing)
    {
        if (!existing.EmailVerified || existing.IsPlatformAdmin || existing.IsAssistant)
        {
            logger.LogWarning(
                "Google sign-in refused — UserId={UserId} cannot be linked by email (EmailVerified={Verified}, PlatformAdmin={Admin}, Assistant={Assistant})",
                existing.Id, existing.EmailVerified, existing.IsPlatformAdmin, existing.IsAssistant);
            return Error.Conflict(
                "Auth.ExternalAccountExists",
                "An account with this email already exists. Sign in the usual way, then connect Google in your account settings.");
        }

        return null;
    }

    private async Task<Result> AddLinkAsync(User user, ExternalIdentity identity, string via, CancellationToken ct)
    {
        externalLoginRepository.Add(NewLink(user.Id, identity));
        var saved = await externalLoginRepository.SaveChangesAsLinkResultAsync(ct);
        if (!saved.IsSuccess)
            return saved;

        await activityLogService.LogAsync(
            userId: user.Id,
            workspaceId: null,
            entityType: "ExternalLogin",
            entityId: user.Id,
            action: "Linked",
            metadata: JsonSerializer.Serialize(new { provider = identity.Provider, via }),
            cancellationToken: ct);
        return Result.Success();
    }

    private async Task<Result<User>> CreateAccountAsync(ExternalIdentity identity, CancellationToken ct)
    {
        // Same switch as registration: a closed sign-up is closed for Google too. Checked before any write.
        if (!await featureGate.IsPlatformEnabledAsync(FeatureRegistry.Keys.SignUp, ct))
        {
            logger.LogWarning("Google sign-up refused — the signUp feature is off");
            return Result<User>.Failure(Error.Forbidden("Auth.SignUpClosed", "Sign-up is currently closed."));
        }

        var adminRole = await roleRepository.GetByNameAsync("Admin", ct);
        if (adminRole is null)
        {
            logger.LogError("Default role 'Admin' is missing from the database — seeding may be broken");
            return Result<User>.Failure(Error.Failure("Auth.DefaultRoleMissing", "Default role 'Admin' is missing."));
        }

        // Exactly what registration builds: a Personal workspace the person administers alone.
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = "Personal", Kind = WorkspaceKind.Personal };
        workspaceRepository.Add(workspace);

        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = identity.Email,
            FirstName = identity.FirstName,
            LastName = identity.LastName,
            // Nobody knows this password; HasLocalPassword = false records that password login cannot work
            // until the person chooses one (reset by email).
            PasswordHash = passwordHasher.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))),
            HasLocalPassword = false,
            EmailVerified = true,   // Google verified the mailbox
            LastWorkspaceId = workspace.Id,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        userRepository.Add(user);

        workspaceMembershipRepository.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = workspace.Id,
            RoleId = adminRole.Id,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        externalLoginRepository.Add(NewLink(userId, identity));

        var saved = await externalLoginRepository.SaveChangesAsLinkResultAsync(ct);
        if (!saved.IsSuccess)
            return Result<User>.Failure(saved.Error);

        logger.LogInformation("User created from Google sign-in — UserId={UserId} WorkspaceId={WorkspaceId}", userId, workspace.Id);

        await activityLogService.LogAsync(
            userId: null,
            workspaceId: workspace.Id,
            entityType: "User",
            entityId: userId,
            action: "Created",
            metadata: JsonSerializer.Serialize(new { via = "Google" }),
            cancellationToken: ct);
        await activityLogService.LogAsync(
            userId: userId,
            workspaceId: null,
            entityType: "ExternalLogin",
            entityId: userId,
            action: "Linked",
            metadata: JsonSerializer.Serialize(new { provider = identity.Provider, via = "created" }),
            cancellationToken: ct);

        return Result<User>.Success(user);
    }

    private static ExternalLogin NewLink(Guid userId, ExternalIdentity identity) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Provider = identity.Provider,
        Subject = identity.Subject,
        Email = identity.Email,
    };

    /// <summary>One generic answer for every "this identity may not sign in" outcome that must not explain itself.</summary>
    private Result<AuthTokenResponse> Failed(string reason)
    {
        logger.LogWarning("Google sign-in refused — {Reason}", reason);
        return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidExternalLogin", "This Google account cannot be used to sign in."));
    }

    private static IReadOnlyList<MfaChannel> GetEnabledChannels(User user)
    {
        var channels = new List<MfaChannel>();
        if (user.Mfa.IsTotpMfaEnabled) channels.Add(MfaChannel.Totp);
        if (user.Mfa.IsEmailMfaEnabled) channels.Add(MfaChannel.Email);
        if (user.Mfa.IsSmsMfaEnabled) channels.Add(MfaChannel.Sms);
        if (user.Mfa.IsWhatsAppMfaEnabled) channels.Add(MfaChannel.WhatsApp);
        if (user.Mfa.IsPushMfaEnabled) channels.Add(MfaChannel.PushNotification);
        return channels;
    }
}
