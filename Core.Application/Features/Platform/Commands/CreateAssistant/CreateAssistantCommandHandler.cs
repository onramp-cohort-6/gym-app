using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Validation;
using Core.Domain.Identity;

namespace Core.Application.Features.Platform.Commands.CreateAssistant;

public sealed class CreateAssistantCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IPasswordHasher passwordHasher,
    IActivityLogService activityLogService,
    ILogger<CreateAssistantCommandHandler> logger) : IRequestHandler<CreateAssistantCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateAssistantCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<Guid>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin || caller.IsSupportSession)
            return Result<Guid>.Failure(Error.Forbidden("Auth.Forbidden", "Only the platform admin can create support users."));

        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email;
        if (email is not null && await userRepository.ExistsByEmailAsync(email, cancellationToken))
            return Result<Guid>.Failure(Error.Conflict("Users.EmailAlreadyExists", "A user with this email already exists."));

        if (request.Username is not null)
        {
            var usernameCheck = await UsernameChecks.EnsureAvailableAsync(
                userRepository, request.Username, callerIsPlatformAdmin: true, excludeUserId: null, cancellationToken);
            if (!usernameCheck.IsSuccess)
                return Result<Guid>.Failure(usernameCheck.Error);
        }

        var adminRole = await roleRepository.GetByNameAsync("Admin", cancellationToken);
        if (adminRole is null)
            return Result<Guid>.Failure(Error.Failure("Auth.DefaultRoleMissing", "Default role 'Admin' is missing."));

        // The support user's own sign-in home: a Personal organisation they administer (nothing
        // else). Their reach into other organisations is ONLY through AssistantGrant rows.
        var home = new Workspace { Id = Guid.NewGuid(), Name = "Support", Kind = WorkspaceKind.Personal };
        workspaceRepository.Add(home);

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
            MustChangePassword = true,       // the admin chose this password: the assistant must choose their own
            IsAssistant = true,
            LastWorkspaceId = home.Id,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };
        userRepository.Add(user);
        workspaceMembershipRepository.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = home.Id,
            RoleId = adminRole.Id,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
            InvitedByUserId = caller.UserId,
        });

        var saved = await userRepository.SaveChangesAsUsernameResultAsync(request.Username, cancellationToken);
        if (!saved.IsSuccess)
            return Result<Guid>.Failure(saved.Error);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: userId,
            action: "AssistantCreated",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogWarning("Support user created — AssistantId={AssistantId} by {CallerId}", userId, caller.UserId);
        return Result<Guid>.Success(userId);
    }
}
