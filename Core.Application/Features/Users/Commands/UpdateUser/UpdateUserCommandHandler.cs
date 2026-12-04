using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Phone;
using Core.Application.Common.Validation;
using Core.Domain.Identity;

namespace Core.Application.Features.Users.Commands.UpdateUser;

public sealed class UpdateUserCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IUserScopeAuthorizer userScopeAuthorizer,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IWorkspaceRepository workspaceRepository,
    IActivityLogService activityLogService,
    ILogger<UpdateUserCommandHandler> logger) : IRequestHandler<UpdateUserCommand, Result>
{
    public async Task<Result> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var targetUser = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(request.UserId, cancellationToken);
        if (targetUser is null || targetUser.IsDeleted)
        {
            return Result.Failure(Error.NotFound("Users.NotFound", "User not found."));
        }

        if (caller.UserId == targetUser.Id && request.IsActive == false)
        {
            return Result.Failure(Error.Forbidden("Users.CannotDeactivateSelf", "You cannot deactivate your own account."));
        }

        var canManageTarget = await userScopeAuthorizer.EnsureCanManageUserAsync(caller, targetUser, cancellationToken);
        if (!canManageTarget.IsSuccess)
        {
            return canManageTarget;
        }

        // Deactivating the last active platform admin is refused — same invariant as
        // DeleteUser/DeactivateAccount, applied here because IsActive=false is the
        // deactivate path for admin-managed users.
        if (request.IsActive == false && targetUser.IsPlatformAdmin)
        {
            var otherActiveAdmins = await userRepository.CountOtherActivePlatformAdminsAsync(targetUser.Id, cancellationToken);
            var lastAdminViolation = PlatformAdminLastOneRule.RemovalViolation(targetUser, otherActiveAdmins);
            if (lastAdminViolation is not null)
            {
                return Result.Failure(lastAdminViolation);
            }
        }

        // Format applies on write: re-sending the user's own current username (even a legacy
        // value that breaks today's format) is a no-op, never a conflict with themselves.
        var usernameChanged = request.Username is not null
            && !string.Equals(UsernameRules.Display(request.Username!), targetUser.Username, StringComparison.Ordinal);
        if (usernameChanged)
        {
            var usernameCheck = await UsernameChecks.EnsureAvailableAsync(
                userRepository, request.Username!, caller.IsPlatformAdmin, targetUser.Id, cancellationToken);
            if (!usernameCheck.IsSuccess)
                return usernameCheck;
        }

        // A5 (architect decision 3): roleId + workspaceId changes the user's role in THAT
        // workspace's membership — never moves people between workspaces. The user must
        // already be a member there.
        if (request.RoleId is not null || request.WorkspaceId is not null)
        {
            if (request.RoleId is null || request.WorkspaceId is null)
            {
                return Result.Failure(Error.Validation("Users.RoleWorkspacePairRequired", "roleId and workspaceId must be sent together."));
            }

            var newRole = await roleRepository.GetByIdAsync(request.RoleId.Value, cancellationToken);
            if (newRole is null)
            {
                return Result.Failure(Error.NotFound("Roles.NotFound", "Role not found."));
            }

            if (newRole.WorkspaceId is not null && newRole.WorkspaceId != request.WorkspaceId)
            {
                return Result.Failure(Error.Forbidden("Users.RoleWorkspaceMismatch", "Role workspace does not match user workspace."));
            }

            // The tracked member list both locates the target row and feeds the sole-admin
            // rule — demoting the workspace's only Admin is refused here exactly as in
            // UpdateWorkspaceMemberRoleCommandHandler.
            var members = await workspaceMembershipRepository.GetByWorkspaceIdAsync(request.WorkspaceId.Value, cancellationToken);
            var membership = members.FirstOrDefault(m => m.UserId == targetUser.Id);
            if (membership is null)
            {
                return Result.Failure(Error.Validation("Users.NotAMember", "User is not a member of that workspace."));
            }

            var soleAdminViolation = WorkspaceSoleAdminRule.DemotionViolation(members, membership, newRole.Level);
            if (soleAdminViolation is not null)
            {
                return Result.Failure(soleAdminViolation);
            }

            membership.RoleId = request.RoleId.Value;
        }

        if (request.FirstName is not null) targetUser.FirstName = request.FirstName;
        if (request.LastName is not null) targetUser.LastName = request.LastName;
        if (request.ProfilePicUrl is not null) targetUser.ProfilePicUrl = request.ProfilePicUrl;

        var activeStatusChanged = request.IsActive is not null && request.IsActive.Value != targetUser.IsActive;
        if (request.IsActive is not null) targetUser.IsActive = request.IsActive.Value;
        if (usernameChanged)
            targetUser.Username = UsernameRules.Display(request.Username!);
        if (request.DateOfBirth is not null) targetUser.DateOfBirth = request.DateOfBirth;

        if (request.Addresses is not null)
        {
            targetUser.Addresses.Clear();
            foreach (var dto in request.Addresses)
            {
                targetUser.Addresses.Add(new Address
                {
                    Id = Guid.NewGuid(),
                    UserId = targetUser.Id,
                    Label = dto.Label,
                    Street = dto.Street,
                    Floor = dto.Floor,
                    City = dto.City,
                    PostalCode = dto.PostalCode,
                    Country = dto.Country
                });
            }
        }

        if (request.SocialLinks is not null)
        {
            targetUser.SocialLinks.Clear();
            foreach (var dto in request.SocialLinks)
            {
                targetUser.SocialLinks.Add(new SocialLink
                {
                    Id = Guid.NewGuid(),
                    UserId = targetUser.Id,
                    Name = dto.Name,
                    Link = dto.Link
                });
            }
        }

        if (request.PhoneNumbers is not null)
        {
            // The list is replaced as a whole, but a number that stays the same keeps its row (so it stays confirmed and keeps its
            // age, which decides the MFA number); anything new is unconfirmed. While SMS/WhatsApp MFA is on, its number must survive.
            var previous = targetUser.PhoneNumbers.ToList();
            var mfaNumber = targetUser.HasPhoneMfaEnabled ? targetUser.GetMfaPhoneNumber() : null;
            if (mfaNumber is not null
                && !request.PhoneNumbers.Any(d => d.DialCode == mfaNumber.DialCode && d.Number == mfaNumber.Number))
                return Result.Failure(PhoneNumberRules.LockedByMfa(targetUser, mfaNumber)!);

            var kept = new List<PhoneNumber>();
            foreach (var dto in request.PhoneNumbers)
            {
                var existing = previous.FirstOrDefault(p => !kept.Contains(p) && p.DialCode == dto.DialCode && p.Number == dto.Number);
                if (existing is not null)
                {
                    existing.Name = dto.Name;
                    kept.Add(existing);
                    continue;
                }

                targetUser.PhoneNumbers.Add(new PhoneNumber
                {
                    Id = Guid.NewGuid(),
                    UserId = targetUser.Id,
                    Name = dto.Name,
                    DialCode = dto.DialCode,
                    Number = dto.Number
                });
            }
            foreach (var removed in previous.Where(p => !kept.Contains(p)))
                targetUser.PhoneNumbers.Remove(removed);
        }

        // "As Super Admin, if I deactivate a user, his workspace(s) will be deactivated too,
        // even if it has [other] members" — cascades to every workspace this user Admins,
        // regardless of whether other members remain, and reverses the same way on
        // reactivation. Deliberately blunt (doesn't check whether another Admin exists there)
        // per that explicit ask.
        if (activeStatusChanged)
        {
            var adminMemberships = await workspaceMembershipRepository.GetActiveAdminMembershipsByUserIdAsync(targetUser.Id, cancellationToken);
            // One tracked batch read for every administered workspace (was one query per membership).
            var administeredWorkspaces = await workspaceRepository.GetTrackedByIdsAsync(
                adminMemberships.Select(m => m.WorkspaceId).Distinct().ToList(), cancellationToken);
            foreach (var workspace in administeredWorkspaces)
                workspace.IsActive = targetUser.IsActive;
        }

        var saved = await userRepository.SaveChangesAsUsernameResultAsync(usernameChanged ? request.Username : null, cancellationToken);
        if (!saved.IsSuccess)
            return saved;

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: targetUser.Id,
            action: "Updated",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "User updated — UserId={UserId} by CallerUserId={CallerId}",
            request.UserId, caller.UserId);

        return Result.Success();
    }
}
