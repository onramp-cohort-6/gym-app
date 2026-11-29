using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Features;
using Core.Application.Common.Validation;
using Core.Domain.Identity;

namespace Core.Application.Features.Users.Commands.CreateUser;

public sealed class CreateUserCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IPasswordHasher passwordHasher,
    IActivityLogService activityLogService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IWorkspaceRepository workspaceRepository,
    IFeatureGate featureGate,
    ILogger<CreateUserCommandHandler> logger) : IRequestHandler<CreateUserCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
        {
            logger.LogWarning("CreateUser rejected — no authenticated caller");
            return Result<Guid>.Failure(callerResult.Error);
        }
        var caller = callerResult.Value!;

        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();

        if (email is not null && await userRepository.ExistsByEmailAsync(email, cancellationToken))
        {
            logger.LogWarning("CreateUser rejected — Email={Email} already exists", email);
            return Result<Guid>.Failure(Error.Conflict("Users.EmailAlreadyExists", "A user with this email already exists."));
        }

        var targetRole = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (targetRole is null)
        {
            logger.LogWarning("CreateUser rejected — RoleId={RoleId} not found", request.RoleId);
            return Result<Guid>.Failure(Error.NotFound("Roles.NotFound", "Role not found."));
        }

        // Identity creation is a platform-admin action; a non-platform caller needs the force-add feature and permission.
        if (!caller.IsPlatformAdmin)
        {
            // Creating an account directly ("force add") needs the `usersForceAdd` feature to be on for the caller
            // AND the explicit users.force-add permission; everybody else invites by email. A holder who is not a
            // platform admin may only do it in a workspace they administer.
            var forceAddOn = await featureGate.IsEnabledAsync(
                FeatureRegistry.Keys.UsersForceAdd, caller.UserId, caller.WorkspaceId, cancellationToken);
            if (!forceAddOn || !caller.PermissionNames.Contains(PermissionCatalog.Names.UsersForceAdd))
            {
                logger.LogWarning("CreateUser rejected — CallerId={CallerId} may not force-add (feature or users.force-add missing)", caller.UserId);
                return Result<Guid>.Failure(Error.Forbidden("Users.ForceAddNotAllowed", "Invite the person by email instead."));
            }

            if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId!.Value, workspaceMembershipRepository, cancellationToken))
            {
                logger.LogWarning("CreateUser rejected — CallerId={CallerId} is not an admin of WorkspaceId={WorkspaceId}", caller.UserId, request.WorkspaceId);
                return Result<Guid>.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to add people to it."));
            }
        }

        // WorkspaceId is never null here: CreateUserCommandValidator rejects a missing one with
        // 422 Validation.Failed before the handler runs.

        // Role must be global or belong to the target workspace.
        if (targetRole.WorkspaceId is not null && targetRole.WorkspaceId != request.WorkspaceId)
        {
            logger.LogWarning(
                "CreateUser rejected — role WorkspaceId={RoleWorkspace} does not match user WorkspaceId={UserWorkspace}",
                targetRole.WorkspaceId, request.WorkspaceId);
            return Result<Guid>.Failure(Error.Forbidden("Users.RoleWorkspaceMismatch", "Role workspace does not match user workspace."));
        }

        // S6: the organisation's allowed domains apply to a NEW member's email (a username-only
        // user is exempt). With exactly one allowed domain an admin may give just the name
        // (EmailName) and the email is built; with none or several the full email is required.
        var targetWorkspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId!.Value, cancellationToken);
        if (targetWorkspace is null)
            return Result<Guid>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        if (!string.IsNullOrWhiteSpace(request.EmailName))
        {
            if (email is not null)
                return Result<Guid>.Failure(Error.Validation("Users.EmailAndNameGiven", "Give either a full email or an email name, not both."));

            var built = targetWorkspace.Kind == WorkspaceKind.Managed
                ? EmailDomainRules.Build(request.EmailName, targetWorkspace.AllowedDomains)
                : null;
            if (built is null)
                return Result<Guid>.Failure(Error.Validation(
                    "Users.EmailDomainRequired",
                    "Enter the full email address (a name alone works only when the organisation has exactly one allowed domain)."));
            email = built;

            if (await userRepository.ExistsByEmailAsync(email, cancellationToken))
                return Result<Guid>.Failure(Error.Conflict("Users.EmailAlreadyExists", "A user with this email already exists."));
        }

        var domainCheck = WorkspaceDomainGuard.EnsureAllowed(targetWorkspace, email);
        if (!domainCheck.IsSuccess)
            return Result<Guid>.Failure(domainCheck.Error);

        if (request.Username is not null)
        {
            var usernameCheck = await UsernameChecks.EnsureAvailableAsync(
                userRepository, request.Username, caller.IsPlatformAdmin, excludeUserId: null, cancellationToken);
            if (!usernameCheck.IsSuccess)
                return Result<Guid>.Failure(usernameCheck.Error);
        }

        // D8: an admin-created user in a Managed organisation must choose their own password
        // at first sign-in (password only). Personal organisations are never forced.
        var forcePasswordChange = targetWorkspace.Kind == WorkspaceKind.Managed;

        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Username = request.Username is null ? null : UsernameRules.Display(request.Username),
            PasswordHash = passwordHasher.HashPassword(request.Password),
            PasswordChangedAt = DateTimeOffset.UtcNow,
            MustChangePassword = forcePasswordChange,
            LastWorkspaceId = request.WorkspaceId,
            ProfilePicUrl = request.ProfilePicUrl,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };

        userRepository.Add(user);

        // A4: the membership is the real access record — created in the same SaveChanges
        // so the account can never exist outside a workspace.
        workspaceMembershipRepository.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = request.WorkspaceId!.Value,
            RoleId = request.RoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
            InvitedByUserId = caller.UserId,
        });
        var saved = await userRepository.SaveChangesAsUsernameResultAsync(request.Username, cancellationToken);
        if (!saved.IsSuccess)
            return Result<Guid>.Failure(saved.Error);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "User",
            entityId: user.Id,
            action: "Created",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "User created — NewUserId={NewUserId} Email={Email} RoleId={RoleId} WorkspaceId={WorkspaceId} by CallerUserId={CallerId}",
            user.Id, user.Email, request.RoleId, request.WorkspaceId, caller.UserId);

        return Result<Guid>.Success(user.Id);
    }
}
