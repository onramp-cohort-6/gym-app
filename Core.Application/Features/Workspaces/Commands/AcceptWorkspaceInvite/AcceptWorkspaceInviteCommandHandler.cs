using Core.Application.Common.Authorization;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;

public sealed class AcceptWorkspaceInviteCommandHandler(
    IWorkspaceInviteRepository workspaceInviteRepository,
    IWorkspaceRepository workspaceRepository,
    IUserRepository userRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IPasswordHasher passwordHasher,
    ITokenHasher tokenHasher,
    IActivityLogService activityLogService,
    ILogger<AcceptWorkspaceInviteCommandHandler> logger) : IRequestHandler<AcceptWorkspaceInviteCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AcceptWorkspaceInviteCommand request, CancellationToken cancellationToken)
    {
        var invite = await workspaceInviteRepository.GetByTokenHashAsync(tokenHasher.Hash(request.RawToken), cancellationToken);
        if (invite is null || invite.AcceptedAt is not null || invite.ExpiresAt < DateTimeOffset.UtcNow)
        {
            return Result<Guid>.Failure(Error.NotFound("Invite.InvalidOrExpired", "This invite link is invalid or has expired."));
        }

        // A suspended workspace takes nobody in until a platform admin reactivates it.
        var inviteWorkspace = await workspaceRepository.GetByIdAsync(invite.WorkspaceId, cancellationToken);
        if (inviteWorkspace is { IsSuspended: true })
        {
            return Result<Guid>.Failure(Error.Forbidden(
                "Workspace.Suspended", "This workspace is suspended. Contact the platform administrator."));
        }

        var existingUser = await userRepository.GetByEmailAsync(invite.Email, cancellationToken);
        Guid userId;

        if (existingUser is not null)
        {
            var existingMembership = await workspaceMembershipRepository.GetAsync(existingUser.Id, invite.WorkspaceId, cancellationToken);
            if (CurrentMembership.Blocks(existingMembership))
            {
                return Result<Guid>.Failure(Error.Conflict("Workspace.AlreadyMember", "You're already a member of this workspace."));
            }

            workspaceMembershipRepository.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = existingUser.Id,
                WorkspaceId = invite.WorkspaceId,
                RoleId = invite.RoleId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
                InvitedByUserId = invite.InvitedByUserId,
            });
            userId = existingUser.Id;
        }
        else
        {
            if (string.IsNullOrEmpty(request.Password))
                return Result<Guid>.Failure(Error.Validation("Invite.PasswordRequired", "A password is required to create your account."));

            userId = Guid.NewGuid();
            var newUser = new User
            {
                Id = userId,
                Email = invite.Email,
                FirstName = request.FirstName,
                LastName = request.LastName,
                PasswordHash = passwordHasher.HashPassword(request.Password),
                PasswordChangedAt = DateTimeOffset.UtcNow,
                // Clicking the invite link proves the email — no separate verification step,
                // same reasoning Plan.md Phase 20 already documents for admin-created accounts.
                EmailVerified = true,
                LastWorkspaceId = invite.WorkspaceId,
                Mfa = new MfaSettings { UserId = userId },
                Notifications = new NotificationSettings { UserId = userId },
            };
            userRepository.Add(newUser);

            workspaceMembershipRepository.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                WorkspaceId = invite.WorkspaceId,
                RoleId = invite.RoleId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
                InvitedByUserId = invite.InvitedByUserId,
            });
        }

        // Spend the link atomically before anything is saved: of several parallel accepts only one gets past this
        // line, the rest are refused like any used link (and the entities they tracked are never saved).
        if (!await workspaceInviteRepository.TryClaimAsync(invite.Id, cancellationToken))
        {
            return Result<Guid>.Failure(Error.NotFound("Invite.InvalidOrExpired", "This invite link is invalid or has expired."));
        }

        invite.AcceptedAt = DateTimeOffset.UtcNow;
        try
        {
            await workspaceInviteRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // The claim already spent the link; a failed save must not burn it.
            await workspaceInviteRepository.ReleaseClaimAsync(invite.Id, CancellationToken.None);
            throw;
        }

        logger.LogInformation(
            "Workspace invite accepted — WorkspaceId={WorkspaceId} UserId={UserId} NewAccount={NewAccount}",
            invite.WorkspaceId, userId, existingUser is null);

        await activityLogService.LogAsync(
            userId: userId,
            workspaceId: invite.WorkspaceId,
            entityType: "WorkspaceMembership",
            entityId: userId,
            action: "InviteAccepted",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result<Guid>.Success(userId);
    }
}
