using System.Security.Cryptography;
using System.Text.Json;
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

namespace Core.Application.Features.Workspaces.Commands.ResendWorkspaceInvite;

public sealed class ResendWorkspaceInviteCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IWorkspaceInviteRepository workspaceInviteRepository,
    IUserRepository userRepository,
    IChannelLimitsProvider limitsProvider,
    ITokenHasher tokenHasher,
    IEmailSender emailSender,
    IActivityLogService activityLogService,
    IOptions<AppUrlOptions> appUrlOptions,
    IOptions<EmailOptions> emailOptions,
    ILogger<ResendWorkspaceInviteCommandHandler> logger) : IRequestHandler<ResendWorkspaceInviteCommand, Result<ResendWorkspaceInviteResponse>>
{
    private const int ExpiresInDays = 7;

    public async Task<Result<ResendWorkspaceInviteResponse>> Handle(ResendWorkspaceInviteCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ResendWorkspaceInviteResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
            return Result<ResendWorkspaceInviteResponse>.Failure(
                Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to resend invites."));
        }

        var invite = await workspaceInviteRepository.GetByIdAsync(request.WorkspaceId, request.InviteId, cancellationToken);
        if (invite is null)
            return Result<ResendWorkspaceInviteResponse>.Failure(Error.NotFound("Invite.NotFound", "Invite not found."));
        if (invite.AcceptedAt is not null)
        {
            return Result<ResendWorkspaceInviteResponse>.Failure(
                Error.Conflict("Invite.AlreadyAccepted", "That invite has already been accepted."));
        }

        // Same configurable per-recipient cooldown as the first send, measured from the last time the email went out.
        var emailLimits = await limitsProvider.GetEmailAsync(cancellationToken);
        var lastSent = invite.UpdatedAt ?? invite.CreatedAt;
        if (emailLimits.InviteCooldown > TimeSpan.Zero && DateTimeOffset.UtcNow - lastSent < emailLimits.InviteCooldown)
        {
            var wait = emailLimits.InviteCooldown - (DateTimeOffset.UtcNow - lastSent);
            return Result<ResendWorkspaceInviteResponse>.Failure(Error.Conflict(
                "Invites.TooSoon",
                $"That person was invited a moment ago. Try again in {Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes))} minute(s)."));
        }

        // The old link dies with the old hash; the new token only ever exists in the email.
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        invite.TokenHash = tokenHasher.Hash(rawToken);
        invite.ExpiresAt = DateTimeOffset.UtcNow.AddDays(ExpiresInDays);
        await workspaceInviteRepository.SaveChangesAsync(cancellationToken);

        var inviteUrl = $"{appUrlOptions.Value.FrontendBaseUrl.TrimEnd('/')}/invite/{Uri.EscapeDataString(rawToken)}";
        var sender = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        var senderName = sender is null
            ? string.Empty
            : $"{sender.FirstName} {sender.LastName}".Trim() is { Length: > 0 } full ? full : sender.Email ?? string.Empty;
        var invitation = InviteEmail.Build(
            senderName, invite.Workspace.Name, invite.Role.Name, inviteUrl, ExpiresInDays, emailOptions.Value);
        await emailSender.SendAsync(invite.Email, invitation.Subject, invitation.Html, invitation.Text, cancellationToken);

        logger.LogInformation(
            "Workspace invite resent — WorkspaceId={WorkspaceId} InviteId={InviteId} By={By}",
            request.WorkspaceId, invite.Id, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "WorkspaceInvite",
            entityId: invite.Id,
            action: "Resent",
            metadata: JsonSerializer.Serialize(new { email = invite.Email }),
            cancellationToken: cancellationToken);

        return Result<ResendWorkspaceInviteResponse>.Success(
            new ResendWorkspaceInviteResponse(invite.Id, invite.Email, invite.ExpiresAt));
    }
}
