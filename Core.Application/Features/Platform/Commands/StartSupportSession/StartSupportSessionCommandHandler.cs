using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Application.Features.Platform.Commands.StartSupportSession;

public sealed class StartSupportSessionCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IWorkspaceRepository workspaceRepository,
    IRoleRepository roleRepository,
    IAssistantGrantRepository assistantGrantRepository,
    IJwtTokenProvider jwtTokenProvider,
    IOptions<JwtOptions> jwtOptions,
    IActivityLogService activityLogService,
    ILogger<StartSupportSessionCommandHandler> logger) : IRequestHandler<StartSupportSessionCommand, Result<StartSupportSessionResponse>>
{
    public async Task<Result<StartSupportSessionResponse>> Handle(StartSupportSessionCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<StartSupportSessionResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // Only the platform admin and support users; never from inside a support session
        // (the pipeline refuses that too — this is the second lock).
        if (caller.IsSupportSession || !(caller.IsPlatformAdmin || caller.IsAssistant))
        {
            logger.LogWarning("StartSupportSession refused — UserId={UserId}", caller.UserId);
            return Result<StartSupportSessionResponse>.Failure(Error.Forbidden(
                "Auth.Forbidden", "Only the platform admin or a support user can start a support session."));
        }

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result<StartSupportSessionResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));
        if (!passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            return Result<StartSupportSessionResponse>.Failure(Error.Unauthorized(
                "Auth.InvalidCredentials", "Current password is required."));

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null || !workspace.IsUsable)
            return Result<StartSupportSessionResponse>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (role is null || role.Level < 1 || (role.WorkspaceId is not null && role.WorkspaceId != workspace.Id))
            return Result<StartSupportSessionResponse>.Failure(Error.NotFound("Roles.NotFound", "Role not found for this organisation."));

        // A support user enters only the (organisation, role) pairs the platform admin granted.
        if (!caller.IsPlatformAdmin &&
            !await assistantGrantRepository.HasGrantAsync(caller.UserId, workspace.Id, role.Id, cancellationToken))
        {
            logger.LogWarning(
                "StartSupportSession refused — assistant {UserId} has no grant for Workspace={WorkspaceId} Role={RoleId}",
                caller.UserId, workspace.Id, role.Id);
            return Result<StartSupportSessionResponse>.Failure(Error.Forbidden(
                "SupportSession.NotGranted", "You are not granted this organisation and role."));
        }

        var lifetime = TimeSpan.FromMinutes(Math.Clamp(jwtOptions.Value.SupportSessionMinutes, 1, 120));
        var permissions = GymPermissionRule.Apply(
            await userRepository.GetPermissionNamesByRoleIdAsync(role.Id, cancellationToken), workspace);
        var token = jwtTokenProvider.GenerateSupportSessionToken(
            user.Id, user.Email, permissions, Guid.NewGuid(), workspace.Id, role.Id, role.Level, lifetime);
        var expiresAt = DateTimeOffset.UtcNow.Add(lifetime);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: workspace.Id,
            entityType: "Workspace",
            entityId: workspace.Id,
            action: "SupportSessionStarted",
            metadata: JsonSerializer.Serialize(new
            {
                actingRole = role.Id,
                roleName = role.Name,
                minutes = lifetime.TotalMinutes,
                asPlatformAdmin = caller.IsPlatformAdmin,
            }),
            cancellationToken: cancellationToken);

        logger.LogWarning(
            "Support session started — RealUserId={UserId} Workspace={WorkspaceId} ActingRole={RoleId} Minutes={Minutes}",
            caller.UserId, workspace.Id, role.Id, lifetime.TotalMinutes);

        return Result<StartSupportSessionResponse>.Success(new StartSupportSessionResponse(
            token, expiresAt, workspace.Id, role.Id, workspace.Name, role.Name));
    }
}
