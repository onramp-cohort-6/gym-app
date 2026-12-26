using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Infrastructure.Identity;

public sealed class CallerContextService(
    ICurrentUserService currentUserService,
    IUserRepository userRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IWorkspaceRepository workspaceRepository,
    IRoleRepository roleRepository,
    IAssistantGrantRepository assistantGrantRepository,
    IApiKeyService apiKeyService,
    ITenantScope tenantScope,
    ILogger<CallerContextService> logger) : ICallerContextService
{
    private Task<Result<CallerContext>>? _cached;

    public Task<Result<CallerContext>> GetAsync(CancellationToken cancellationToken = default)
    {
        _cached ??= LoadAndScopeAsync(cancellationToken);
        return _cached;
    }

    // The tenancy filter learns the session workspace only from a context that passed every check
    // below (live membership, usable workspace). Until then gym-scoped queries return nothing.
    private async Task<Result<CallerContext>> LoadAndScopeAsync(CancellationToken cancellationToken)
    {
        var result = await LoadAsync(cancellationToken);
        if (result.IsSuccess && result.Value is { } context)
            tenantScope.UseWorkspace(context.WorkspaceId);
        return result;
    }

    private async Task<Result<CallerContext>> LoadAsync(CancellationToken cancellationToken)
    {
        // Phase 13: a principal built by the API-key handler. Resolved from the live key row, never from
        // claims, and never mixed with the user/membership path below.
        if (currentUserService.ApiKeyId is { } apiKeyId)
            return await LoadApiKeyAsync(apiKeyId, cancellationToken);

        var userId = currentUserService.UserId;

        // S4b: a username-only user has no email, so the token may carry none — the user id is
        // the only identity the session needs (the live user row is re-read below).
        if (userId is null)
        {
            logger.LogWarning("Caller context resolution failed — no UserId in token");
            return Result<CallerContext>.Failure(Error.Unauthorized("Auth.Unauthorized", "Unauthorized."));
        }

        var user = await userRepository.GetIdentityAsync(userId.Value, cancellationToken);
        if (user is null || user.IsDeleted || !user.IsActive)
        {
            logger.LogWarning(
                "Caller context resolution failed — UserId={UserId} not found, deleted, or inactive",
                userId.Value);
            return Result<CallerContext>.Failure(Error.Unauthorized("Auth.Unauthorized", "Unauthorized."));
        }

        if (currentUserService.IsSupportSession)
            return await LoadSupportSessionAsync(user, cancellationToken);

        // The session's workspace comes from the token's workspace_id claim; identity (role,
        // permissions) comes from the caller's membership there — never from User.WorkspaceId/RoleId.
        // One query, membership + Role + Workspace. Resolved against the database on every
        // request, so removed memberships, deactivated workspaces, and role changes take effect
        // immediately rather than at the next token expiry.
        var workspaceId = currentUserService.WorkspaceId;
        var membership = workspaceId is null
            ? null
            : await workspaceMembershipRepository.GetAsync(user.Id, workspaceId.Value, cancellationToken);

        if (membership is null || !membership.IsActive || !membership.Workspace.IsUsable)
        {
            logger.LogWarning(
                "Caller context resolution failed — UserId={UserId} has no active membership in session WorkspaceId={WorkspaceId} (or workspace is inactive)",
                user.Id, workspaceId);
            return Result<CallerContext>.Failure(Error.Unauthorized(
                "Auth.WorkspaceAccessRevoked",
                "Your access to this workspace has been revoked."));
        }

        var permissionNames = await userRepository.GetPermissionNamesByRoleIdAsync(membership.RoleId, cancellationToken);
        var permissionsSet = GymPermissionRule.Apply(permissionNames, membership.Workspace)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Platform powers live on the identity — a platform admin keeps every permission
        // regardless of which role their membership carries in the session workspace.
        if (user.IsPlatformAdmin)
            permissionsSet.UnionWith(PermissionCatalog.All.Select(p => p.Name));

        logger.LogDebug(
            "Caller context resolved — UserId={UserId} Email={Email} IsPlatformAdmin={IsPlatformAdmin} RoleLevel={RoleLevel} WorkspaceId={WorkspaceId} Permissions={PermissionCount}",
            user.Id, user.Email, user.IsPlatformAdmin, membership.Role.Level, membership.WorkspaceId, permissionsSet.Count);

        return Result<CallerContext>.Success(new CallerContext(
            user.Id,
            user.Email,
            user.IsPlatformAdmin,
            membership.WorkspaceId,
            membership.RoleId,
            membership.Role.Level,
            permissionsSet,
            currentUserService.SessionId,
            user.EmailVerified,
            user.MustChangeCredentials,
            PasswordChangeRule.IsRequired(
                user.MustChangePassword, user.PasswordChangedAt,
                membership.Workspace.Kind, membership.Workspace.PasswordChangeRequiredSince),
            IsAssistant: user.IsAssistant));
    }

    // Phase 13: an API key acts as its workspace with the key's effective permissions only. The key is
    // re-evaluated from the database (revoked, expired, creator or workspace gone → 401), the workspace comes
    // from the KEY (a mismatching claim is refused), and the context can never be a platform admin or an admin
    // of anything: least-privileged role level, no role, no email, no session.
    private async Task<Result<CallerContext>> LoadApiKeyAsync(Guid apiKeyId, CancellationToken ct)
    {
        var unauthorized = Result<CallerContext>.Failure(Error.Unauthorized("Auth.Unauthorized", "Unauthorized."));

        var auth = await apiKeyService.ResolveAsync(apiKeyId, ct);
        if (auth.Access is not { } access)
        {
            logger.LogWarning("Caller context refused for API key {ApiKeyId} ({Reason})", apiKeyId, auth.Denial);
            return unauthorized;
        }

        if (currentUserService.WorkspaceId != access.WorkspaceId || currentUserService.UserId != access.CreatedByUserId)
            return unauthorized;

        return Result<CallerContext>.Success(new CallerContext(
            access.CreatedByUserId,
            Email: null,
            IsPlatformAdmin: false,
            access.WorkspaceId,
            RoleId: Guid.Empty,
            RoleLevel: ApiKeyRoleLevel,
            access.Permissions,
            SessionId: null,
            EmailVerified: true,
            MustChangeCredentials: false,
            MustChangePassword: false,
            ApiKeyId: access.KeyId));
    }

    /// <summary>Numerically above any real role level, so every "only below my own level" rule treats a key as the least privileged caller.</summary>
    private const int ApiKeyRoleLevel = 10_000;

    // S6: a support-session token acts as a CHOSEN ROLE in an organisation the real user is not a
    // member of. Every request re-checks, from the live DB, that the real user may still do this
    // (platform admin, or an assistant holding exactly this grant) and that the organisation and
    // role still exist; the context is never platform-admin, so every platform-only and
    // identity-write handler refuses it by construction.
    private async Task<Result<CallerContext>> LoadSupportSessionAsync(User user, CancellationToken ct)
    {
        var workspaceId = currentUserService.WorkspaceId;
        var roleId = currentUserService.ActingRoleId;
        var revoked = Result<CallerContext>.Failure(Error.Unauthorized(
            "Auth.SupportSessionRevoked", "This support session is no longer allowed."));

        if (workspaceId is null || roleId is null)
            return revoked;

        var mayAct = user.IsPlatformAdmin ||
                     (user.IsAssistant && await assistantGrantRepository.HasGrantAsync(user.Id, workspaceId.Value, roleId.Value, ct));
        if (!mayAct)
        {
            logger.LogWarning("Support session refused — UserId={UserId} no longer allowed WorkspaceId={WorkspaceId}", user.Id, workspaceId);
            return revoked;
        }

        var workspace = await workspaceRepository.GetByIdAsync(workspaceId.Value, ct);
        var role = await roleRepository.GetByIdAsync(roleId.Value, ct);
        if (workspace is null || !workspace.IsUsable || role is null || (role.WorkspaceId is not null && role.WorkspaceId != workspaceId))
            return revoked;

        var permissionNames = await userRepository.GetPermissionNamesByRoleIdAsync(role.Id, ct);
        return Result<CallerContext>.Success(new CallerContext(
            user.Id,
            user.Email,
            IsPlatformAdmin: false,
            workspaceId.Value,
            role.Id,
            role.Level,
            GymPermissionRule.Apply(permissionNames, workspace).ToHashSet(StringComparer.OrdinalIgnoreCase),
            currentUserService.SessionId,
            user.EmailVerified,
            user.MustChangeCredentials,
            MustChangePassword: false,
            IsAssistant: user.IsAssistant,
            IsSupportSession: true));
    }
}
