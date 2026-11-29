using Core.Application.Common.Features;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;
using Core.Application.Common.Validation;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.Register;

public sealed class RegisterCommandHandler(
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IPasswordHasher passwordHasher,
    IVerificationCodeIssuer verificationCodeIssuer,
    IOrganisationPolicy policy,
    IFeatureGate featureGate,
    IActivityLogService activityLogService,
    ILogger<RegisterCommandHandler> logger) : IRequestHandler<RegisterCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        // Public sign-up exists only while the platform `signUp` feature is on. Checked before ANY write
        // (not even the duplicate-email activity row), so a refused registration leaves nothing behind.
        if (!await featureGate.IsPlatformEnabledAsync(FeatureRegistry.Keys.SignUp, cancellationToken))
        {
            logger.LogWarning("Registration rejected — the signUp feature is off");
            return Result<Guid>.Failure(Error.Forbidden(
                "Auth.SignUpClosed", "Sign-up is currently closed."));
        }

        if (await userRepository.ExistsByEmailAsync(request.Email, cancellationToken))
        {
            logger.LogWarning("Registration rejected — email already exists");

            await activityLogService.LogAsync(
                userId: null,
                workspaceId: null,
                entityType: "Auth",
                entityId: Guid.Empty,
                action: "RegisterFailed",
                metadata: JsonSerializer.Serialize(new { request.Email }),
                cancellationToken: cancellationToken);

            return Result<Guid>.Failure(Error.Conflict(
                "Auth.EmailAlreadyExists",
                "A user with this email already exists."));
        }

        // Public sign-up is never a platform admin, so reserved names are refused here.
        if (request.Username is not null)
        {
            var usernameCheck = await UsernameChecks.EnsureAvailableAsync(
                userRepository, request.Username, callerIsPlatformAdmin: false, excludeUserId: null, cancellationToken);
            if (!usernameCheck.IsSuccess)
                return Result<Guid>.Failure(usernameCheck.Error);
        }

        // Phase 19: every user gets a workspace on registration, always — no special-casing,
        // no user with zero workspaces. They're the sole member of it, with the Admin role
        // (renamed later if they like; "Personal" is just the starting name).
        var adminRole = await roleRepository.GetByNameAsync("Admin", cancellationToken);
        if (adminRole is null)
        {
            logger.LogError("Default role 'Admin' is missing from the database — seeding may be broken");
            return Result<Guid>.Failure(Error.Failure(
                "Auth.DefaultRoleMissing",
                "Default role 'Admin' is missing."));
        }

        var personalWorkspace = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = "Personal",
            Kind = WorkspaceKind.Personal,
        };
        workspaceRepository.Add(personalWorkspace);

        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Username = request.Username is null ? null : UsernameRules.Display(request.Username),
            PasswordHash = passwordHasher.HashPassword(request.Password),
            PasswordChangedAt = DateTimeOffset.UtcNow,
            LastWorkspaceId = personalWorkspace.Id,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };

        userRepository.Add(user);

        workspaceMembershipRepository.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = personalWorkspace.Id,
            RoleId = adminRole.Id,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });

        // Registration never fails for lack of email: while the email service is inactive no
        // verification token is created and nothing is sent.
        var emailActive = await policy.IsEnabledAsync(Capability.EmailVerification, cancellationToken);

        var saved = await userRepository.SaveChangesAsUsernameResultAsync(request.Username, cancellationToken);
        if (!saved.IsSuccess)
            return Result<Guid>.Failure(saved.Error);

        if (emailActive)
        {
            // S9: the one-time 6-digit code through the shared template. A failed send never
            // fails the registration (the user can ask for a new code from the verification screen).
            var issued = await verificationCodeIssuer.IssueAsync(user, enforceCooldown: false, cancellationToken);
            if (!issued.IsSuccess)
                logger.LogWarning("Registration verification code not sent — UserId={UserId} Code={Code}", user.Id, issued.Error.Code);
        }

        logger.LogInformation(
            "User registered — UserId={UserId} Email={Email} WorkspaceId={WorkspaceId}",
            user.Id, user.Email, personalWorkspace.Id);

        await activityLogService.LogAsync(
            userId: null,
            workspaceId: personalWorkspace.Id,
            entityType: "User",
            entityId: user.Id,
            action: "Created",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result<Guid>.Success(user.Id);
    }
}
