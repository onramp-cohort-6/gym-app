using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Application.Common.Phone;
using Core.Application.Common.Policy;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Queries.Login;

public sealed class LoginQueryHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITokenIssuanceService tokenIssuanceService,
    IMfaChallengeTokenService mfaChallengeTokenService,
    IRefreshTokenRepository refreshTokenRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    ISessionWorkspaceResolver sessionWorkspaceResolver,
    ICurrentUserService currentUserService,
    INewDeviceLoginAlerter newDeviceLoginAlerter,
    IActivityLogService activityLogService,
    IOrganisationPolicy policy,
    IFeatureGate featureGate,
    ILogger<LoginQueryHandler> logger) : IRequestHandler<LoginQuery, Result<AuthTokenResponse>>
{
    // Produced once by the real hasher, so it always has the real hashes' cost and format;
    // never a hand-written string. A racing first call just computes it twice.
    private static string? _dummyHash;

    private static string DummyHash(IPasswordHasher hasher) =>
        _dummyHash ??= hasher.HashPassword(Guid.NewGuid().ToString("N"));

    private async Task<User?> FindUserAsync(string identifier, CancellationToken cancellationToken)
    {
        if (identifier.Contains('@'))
            return await userRepository.GetByEmailWithRoleAsync(identifier, cancellationToken);

        if (PhoneNumberRules.IsPlusForm(identifier))
            return await FindByPhoneAsync(identifier, cancellationToken);

        var byUsername = await userRepository.GetByUsernameWithRoleAsync(UsernameRules.Normalize(identifier), cancellationToken);
        return byUsername ?? await FindByPhoneAsync(identifier, cancellationToken);
    }

    /// <summary>
    /// Sign-in by phone number: only a CONFIRMED number matches (it is unique across accounts), only in international form, and
    /// only while the platform feature <c>phoneLogin</c> is on. Anything else is "no such user", which the caller turns into the
    /// same generic 401 as a wrong password. The password is still required.
    /// </summary>
    private async Task<User?> FindByPhoneAsync(string identifier, CancellationToken cancellationToken)
    {
        if (!PhoneNumberRules.TryParseLoginIdentifier(identifier, out var e164))
            return null;
        if (!await featureGate.IsPlatformEnabledAsync(FeatureRegistry.Keys.PhoneLogin, cancellationToken))
            return null;
        return await userRepository.GetByConfirmedPhoneWithRoleAsync(e164, cancellationToken);
    }

    public async Task<Result<AuthTokenResponse>> Handle(LoginQuery request, CancellationToken cancellationToken)
    {
        var identifier = request.EffectiveIdentifier;
        // A phone number is personal data: logs carry it masked (last four digits), like every other phone log.
        var logIdentifier = PhoneNumberRules.IsPlusForm(identifier) ? WhatsAppAddress.Mask(identifier) : identifier;
        logger.LogDebug("Login attempt for Identifier={Identifier}", logIdentifier);

        // An identifier is an email ('@'), an international phone number (a leading '+', or '00') or a username. A username
        // can never contain '@' or '+', so those decide the lookup alone. '00...' is also a legal username shape, so a
        // username wins when one exists and the phone lookup runs only after it finds nobody. Every route ends in the same
        // single "missing -> generic 401" branch below: nothing tells the caller which kind of identifier matched.
        var user = await FindUserAsync(identifier, cancellationToken);

        // Missing and deleted accounts stay indistinguishable from a wrong password: the same
        // generic 401 AND the same cost — one hash verification against a dummy hash, so the
        // response time does not reveal whether the identifier exists.
        // A locked account behaves like a wrong password (dummy hash, same 401): the lock itself
        // must not become an oracle, and a correct password does not bypass it.
        if (user is null || user.IsDeleted || user.IsLockedOut)
        {
            passwordHasher.VerifyPassword(request.Password, DummyHash(passwordHasher));
            logger.LogWarning("Login failed for Identifier={Identifier} — invalid credentials", logIdentifier);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized(
                "Auth.InvalidCredentials",
                "Invalid email or password."));
        }

        // The password is verified BEFORE IsActive so a deactivated account can be told
        // why — but only to someone who proved the password. Every other failure stays the
        // generic 401, keeping account existence/status hidden from everyone else.
        if (!passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            // Atomic counter (one UPDATE per attempt), so a burst of parallel wrong passwords is counted in full.
            if (await userRepository.RegisterFailedLoginAsync(user.Id, cancellationToken))
                logger.LogWarning("Account locked after repeated failed logins — UserId={UserId}", user.Id);
            logger.LogWarning("Login failed for Identifier={Identifier} — invalid credentials or inactive account", logIdentifier);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized(
                "Auth.InvalidCredentials",
                "Invalid email or password."));
        }

        var needsRehash = passwordHasher.NeedsRehash(user.PasswordHash);
        if (user.FailedLoginCount != 0 || user.LockedUntil is not null || needsRehash)
        {
            user.FailedLoginCount = 0;
            user.LockedUntil = null;
            // Transparent upgrade: only here is the plaintext known and verified.
            if (needsRehash)
                user.PasswordHash = passwordHasher.HashPassword(request.Password);
            await userRepository.SaveChangesAsync(cancellationToken);
        }

        if (!user.IsActive)
        {
            logger.LogWarning("Login refused for Identifier={Identifier} — account deactivated", logIdentifier);
            return Result<AuthTokenResponse>.Failure(Error.Forbidden(
                "Auth.AccountDeactivated",
                "Your account has been deactivated. Contact your administrator."));
        }

        // The session's workspace: the last one the user picked (LastWorkspaceId) when still
        // usable, otherwise the oldest active membership. Resolved up-front — before the MFA
        // short-circuit — so a user with nowhere to land gets an actionable message instead of
        // an MFA challenge for a login that can never succeed. A deactivated "current"
        // workspace just means landing in a different one (unlike the pre-A2 behavior, which
        // blocked the whole login when User.WorkspaceId pointed at a suspended workspace).
        var sessionMembership = await sessionWorkspaceResolver.ResolveAsync(user, user.LastWorkspaceId, cancellationToken);
        if (sessionMembership is null)
        {
            var hasMemberships = await workspaceMembershipRepository.ExistsForUserAsync(user.Id, cancellationToken);
            logger.LogWarning(
                "Login blocked for Identifier={Identifier} — no usable workspace (HasMemberships={HasMemberships})",
                logIdentifier, hasMemberships);
            return Result<AuthTokenResponse>.Failure(hasMemberships
                ? Error.Forbidden("Auth.WorkspaceDeactivated", "Your workspace has been deactivated. Contact your administrator.")
                : Error.Forbidden("Auth.NoUsableWorkspace", "You are not a member of any workspace. Contact your administrator."));
        }

        var snapshot = await policy.GetSnapshotAsync(cancellationToken);

        // When MFA is disabled app-wide, it stands down entirely — a user who previously
        // enabled a channel is NOT challenged. See Plan.md, Resolved Decisions Log, item 18: this is a deliberate all-or-
        // nothing switch, not a "block new enrollment only" toggle.
        // Channels whose delivery service is inactive are dropped (nothing runs against a stub
        // and pretends to work); if none remain the login proceeds without a challenge, so a
        // user is never locked out by a service that can't deliver.
        var enabledChannels = snapshot.MfaFeatureEnabled ? GetEnabledChannels(user) : [];
        var availableChannels = enabledChannels.Where(snapshot.MfaChannels.Contains).ToList();
        foreach (var skipped in enabledChannels.Except(availableChannels))
        {
            logger.LogWarning(
                "MFA channel skipped at login, its service is not active — UserId={UserId} Channel={Channel}",
                user.Id, skipped);
        }

        if (availableChannels.Count > 0)
        {
            logger.LogInformation("Password verified, MFA challenge issued — UserId={UserId} Email={Email} Channels={Channels}",
                user.Id, user.Email, string.Join(',', availableChannels));
            var preferredChannel = availableChannels.Contains(user.Mfa.PreferredMfaChannel)
                ? user.Mfa.PreferredMfaChannel
                : availableChannels[0];
            var challengeToken = mfaChallengeTokenService.GenerateChallengeToken(user.Id, availableChannels, preferredChannel);
            return Result<AuthTokenResponse>.Success(new AuthTokenResponse(
                string.Empty, string.Empty,
                RequiresMfa: true,
                MfaChallengeToken: challengeToken,
                AvailableChannels: availableChannels,
                PreferredChannel: preferredChannel));
        }

        // Plan.md decision #7: a client family this account has never signed in with raises an alert (never a refusal).
        // Checked before the new session's row exists, so the history cannot contain this sign-in.
        await newDeviceLoginAlerter.CheckAsync(
            user.Id, sessionMembership.WorkspaceId, currentUserService.UserAgent, cancellationToken);

        var response = await tokenIssuanceService.IssueAsync(
            user,
            sessionMembership.WorkspaceId,
            ipAddress: currentUserService.IpAddress,
            userAgent: currentUserService.UserAgent,
            cancellationToken: cancellationToken);
        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User logged in — UserId={UserId} Email={Email}", user.Id, user.Email);

        await activityLogService.LogAsync(
            userId: user.Id,
            workspaceId: sessionMembership.WorkspaceId,
            entityType: "Auth",
            entityId: Guid.Empty,
            action: "LoggedIn",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result<AuthTokenResponse>.Success(response);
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
