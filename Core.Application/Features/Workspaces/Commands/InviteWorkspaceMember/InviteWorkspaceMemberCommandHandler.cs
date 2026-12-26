using System.Security.Cryptography;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Limits;
using Core.Application.Common.Options;
using Core.Domain.Identity;

namespace Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;

public sealed class InviteWorkspaceMemberCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IWorkspaceInviteRepository workspaceInviteRepository,
    IChannelLimitsProvider limitsProvider,
    ITokenHasher tokenHasher,
    IEmailSender emailSender,
    IOptions<AppUrlOptions> appUrlOptions,
    IOptions<EmailOptions> emailOptions,
    ILogger<InviteWorkspaceMemberCommandHandler> logger) : IRequestHandler<InviteWorkspaceMemberCommand, Result<InviteWorkspaceMemberResponse>>
{
    public async Task<Result<InviteWorkspaceMemberResponse>> Handle(InviteWorkspaceMemberCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<InviteWorkspaceMemberResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                return Result<InviteWorkspaceMemberResponse>.Failure(
                    Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to invite people."));
            }

        var workspaces = await workspaceRepository.GetByIdsAsync([request.WorkspaceId], cancellationToken);
        if (workspaces.Count == 0)
            return Result<InviteWorkspaceMemberResponse>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        var domainCheck = WorkspaceDomainGuard.EnsureAllowed(workspaces[0], request.Email);
        if (!domainCheck.IsSuccess)
            return Result<InviteWorkspaceMemberResponse>.Failure(domainCheck.Error);

        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (role is null)
            return Result<InviteWorkspaceMemberResponse>.Failure(Error.NotFound("Role.NotFound", "Role not found."));

        var existingUser = await userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (existingUser is not null)
        {
            // Same outcome as AddWorkspaceMemberCommand — no need to round-trip an email when
            // the account already exists.
            var existingMembership = await workspaceMembershipRepository.GetAsync(existingUser.Id, request.WorkspaceId, cancellationToken);
            if (CurrentMembership.Blocks(existingMembership))
            {
                return Result<InviteWorkspaceMemberResponse>.Failure(Error.Conflict(
                    "Workspace.AlreadyMember", "That person is already a member of this workspace."));
            }

            workspaceMembershipRepository.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = existingUser.Id,
                WorkspaceId = request.WorkspaceId,
                RoleId = request.RoleId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
                InvitedByUserId = caller.UserId,
            });
            await workspaceMembershipRepository.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Existing account added via invite — WorkspaceId={WorkspaceId} UserId={UserId} By={By}",
                request.WorkspaceId, existingUser.Id, caller.UserId);

            return Result<InviteWorkspaceMemberResponse>.Success(new InviteWorkspaceMemberResponse(
                true, existingUser.Id, request.Email, request.RoleId, role.Name));
        }

        // Configurable per-recipient cooldown (Integrations page, default 5 minutes): the same person cannot be
        // invited to the same workspace again until it has passed, so a click-happy admin cannot spam an inbox.
        var emailLimits = await limitsProvider.GetEmailAsync(cancellationToken);
        if (emailLimits.InviteCooldown > TimeSpan.Zero
            && await workspaceInviteRepository.GetLatestCreatedAtAsync(request.WorkspaceId, request.Email, cancellationToken) is { } lastInvite
            && DateTimeOffset.UtcNow - lastInvite < emailLimits.InviteCooldown)
        {
            var wait = emailLimits.InviteCooldown - (DateTimeOffset.UtcNow - lastInvite);
            return Result<InviteWorkspaceMemberResponse>.Failure(Error.Conflict(
                "Invites.TooSoon",
                $"That person was invited a moment ago. Try again in {Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes))} minute(s)."));
        }

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        workspaceInviteRepository.Add(new WorkspaceInvite
        {
            Id = Guid.NewGuid(),
            WorkspaceId = request.WorkspaceId,
            Email = request.Email,
            RoleId = request.RoleId,
            InvitedByUserId = caller.UserId,
            TokenHash = tokenHasher.Hash(rawToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
        });
        await workspaceInviteRepository.SaveChangesAsync(cancellationToken);

        var inviteUrl = $"{appUrlOptions.Value.FrontendBaseUrl.TrimEnd('/')}/invite/{Uri.EscapeDataString(rawToken)}";

        // The invitation is built in code (HTML plus a plain-text twin), not from a provider template.
        var inviter = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        var inviterName = inviter is null
            ? string.Empty
            : $"{inviter.FirstName} {inviter.LastName}".Trim() is { Length: > 0 } full ? full : inviter.Email ?? string.Empty;
        var invitation = InviteEmail.Build(
            inviterName, workspaces[0].Name, role.Name, inviteUrl, expiresInDays: 7, emailOptions.Value);
        await emailSender.SendAsync(request.Email, invitation.Subject, invitation.Html, invitation.Text, cancellationToken);

        logger.LogInformation(
            "Workspace invite sent — WorkspaceId={WorkspaceId} Email={Email} By={By}",
            request.WorkspaceId, request.Email, caller.UserId);

        return Result<InviteWorkspaceMemberResponse>.Success(new InviteWorkspaceMemberResponse(
            false, null, request.Email, request.RoleId, role.Name));
    }
}
