using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Domain.Identity;
using Core.Application.Features.Workspaces.Queries.GetWorkspaces;
using Core.Application.Features.Workspaces.Commands.AddWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.CreateWorkspace;
using Core.Application.Features.Workspaces.Commands.DeleteWorkspace;
using Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.ResendWorkspaceInvite;
using Core.Application.Features.Workspaces.Commands.RevokeWorkspaceInvite;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceInvites;
using Core.Application.Features.Workspaces.Commands.LeaveWorkspace;
using Core.Application.Features.Workspaces.Commands.ReactivateWorkspace;
using Core.Application.Features.Workspaces.Commands.RemoveWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.SetPasswordChangeRequired;
using Core.Application.Features.Workspaces.Commands.SetWorkspaceDomains;
using Core.Application.Features.Workspaces.Commands.SuspendWorkspace;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceDomains;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceFlaggedMembers;
using Core.Application.Features.Workspaces.Commands.UpdateWorkspace;
using Core.Application.Features.Workspaces.Commands.UpdateWorkspaceSettings;
using Core.Application.Features.Workspaces.Commands.UploadWorkspaceLogo;
using Core.Application.Features.Workspaces.Commands.DeleteWorkspaceLogo;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceSettings;
using Core.Application.Features.Workspaces.Commands.UpdateWorkspaceMemberRole;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceAssignableRoles;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;

namespace Core.Api.Controllers;

/// <summary>
/// Workspace endpoints — listing, membership management, invites, and self-service creation.
/// Except for <see cref="Create"/> (any authenticated user) and <see cref="GetWorkspaces"/>
/// (<c>users.read</c>), authorization is workspace-scoped and checked in the handlers.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class WorkspacesController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Policies.UsersRead)]
    public async Task<IActionResult> GetWorkspaces(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetWorkspacesQuery(page, pageSize, search), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Rename a workspace. Not gated by a PermissionCatalog policy — authorization is
    /// workspace-scoped (SuperAdmin, or an Admin-level member of this specific workspace),
    /// checked in the handler, same as every other endpoint below.</summary>
    [HttpPut("{workspaceId:guid}")]
    public async Task<IActionResult> Update(Guid workspaceId, UpdateWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { WorkspaceId = workspaceId }, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Branding and settings of the caller's session workspace (name, display name, logo URL, time zone,
    /// currency). Platform admin or an Admin-level member of that workspace, checked in the handler.</summary>
    [HttpGet("mine/settings")]
    public async Task<IActionResult> GetMySettings(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetWorkspaceSettingsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Replaces display name, time zone (IANA id) and currency (ISO 4217) of the session workspace;
    /// a blank value clears the setting. Workspace admin only.</summary>
    [HttpPut("mine/settings")]
    public async Task<IActionResult> UpdateMySettings([FromBody] UpdateWorkspaceSettingsCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Uploads the session workspace's logo (multipart, field <c>file</c>); same image pipeline as avatars,
    /// stored as WebP. Returns the logo URL. Workspace admin only.</summary>
    [HttpPost("mine/logo")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadMyLogo(IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var result = await mediator.Send(new UploadWorkspaceLogoCommand(stream, file.ContentType, file.Length), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Removes the session workspace's logo. Workspace admin only.</summary>
    [HttpDelete("mine/logo")]
    public async Task<IActionResult> DeleteMyLogo(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteWorkspaceLogoCommand(), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Platform admin only: suspend a workspace directly. Members are refused like those of an
    /// inactive workspace; data stays intact. Body (optional): <c>{ reason }</c>. 409 when already suspended,
    /// or when it is the caller's own session workspace.</summary>
    [HttpPost("{workspaceId:guid}/suspend")]
    public async Task<IActionResult> Suspend(Guid workspaceId, [FromBody] SuspendWorkspaceBody? body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SuspendWorkspaceCommand(workspaceId, body?.Reason), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Platform admin only: lift a direct suspension; members regain access on their next request.</summary>
    [HttpPost("{workspaceId:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid workspaceId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ReactivateWorkspaceCommand(workspaceId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Managed organisations only: require every member whose password predates now to
    /// choose a new one (<c>required: true</c>), or clear the requirement (<c>false</c>).
    /// Platform admin or an Admin-level member of this workspace, checked in the handler.</summary>
    [HttpPost("{workspaceId:guid}/password-change-required")]
    public async Task<IActionResult> SetPasswordChangeRequired(Guid workspaceId, [FromBody] SetPasswordChangeRequiredBody body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SetPasswordChangeRequiredCommand(workspaceId, body.Required), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Managed organisations only: set the allowed email domains for new members (exact match, no wildcard). Body: <c>{ domains: ["example.com"] }</c>.</summary>
    [HttpPut("{workspaceId:guid}/allowed-domains")]
    public async Task<IActionResult> SetAllowedDomains(Guid workspaceId, [FromBody] SetAllowedDomainsBody body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SetWorkspaceDomainsCommand(workspaceId, body.Domains), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>The allowed email domains currently saved (platform admin or organisation admin). Returns <c>{ isManaged, domains }</c>.</summary>
    [HttpGet("{workspaceId:guid}/allowed-domains")]
    public async Task<IActionResult> GetAllowedDomains(Guid workspaceId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetWorkspaceDomainsQuery(workspaceId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Members whose email domain is not among the allowed domains (flagged, never removed).</summary>
    [HttpGet("{workspaceId:guid}/flagged-members")]
    public async Task<IActionResult> GetFlaggedMembers(Guid workspaceId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetWorkspaceFlaggedMembersQuery(workspaceId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Permanently delete a workspace. Refuses if it would leave any member with zero
    /// remaining workspaces.</summary>
    [HttpDelete("{workspaceId:guid}")]
    public async Task<IActionResult> Delete(Guid workspaceId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteWorkspaceCommand(workspaceId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Leave a workspace you're a member of — any member, not just admins.</summary>
    [HttpPost("{workspaceId:guid}/leave")]
    public async Task<IActionResult> Leave(Guid workspaceId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new LeaveWorkspaceCommand(workspaceId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Adds an existing account to a workspace with the given role — the minimal
    /// membership-adding capability Phase 19 needs to actually be testable with two real users.
    /// Not gated by a PermissionCatalog policy — authorization is workspace-scoped (SuperAdmin, or
    /// an Admin-level member of this specific workspace), checked in the handler.</summary>
    [HttpPost("{workspaceId:guid}/members")]
    public async Task<IActionResult> AddMember(Guid workspaceId, AddWorkspaceMemberCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { WorkspaceId = workspaceId }, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Lists every member of a workspace, for the workspace-admin "manage members" view
    /// and the SuperAdmin "click a workspace, see its users" view.</summary>
    [HttpGet("{workspaceId:guid}/members")]
    public async Task<IActionResult> GetMembers(
        Guid workspaceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetWorkspaceMembersQuery(workspaceId, page, pageSize, search), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Roles a workspace Admin can assign within this specific workspace — a looser
    /// set than <c>/roles/assignable</c>, see <c>GetWorkspaceAssignableRolesQuery</c>.</summary>
    [HttpGet("{workspaceId:guid}/assignable-roles")]
    public async Task<IActionResult> GetAssignableRoles(
        Guid workspaceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetWorkspaceAssignableRolesQuery(workspaceId, page, pageSize), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Change a member's role within the workspace.</summary>
    [HttpPut("{workspaceId:guid}/members/{userId:guid}")]
    public async Task<IActionResult> UpdateMemberRole(Guid workspaceId, Guid userId, [FromBody] UpdateWorkspaceMemberRoleBody body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateWorkspaceMemberRoleCommand(workspaceId, userId, body.RoleId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Remove a member from the workspace (not for removing yourself — use
    /// <see cref="Leave"/>).</summary>
    [HttpDelete("{workspaceId:guid}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RemoveWorkspaceMemberCommand(workspaceId, userId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Invite someone to the workspace by email — adds them immediately if the email
    /// already has an account, otherwise sends an accept-invite email (Phase 20).</summary>
    [HttpPost("{workspaceId:guid}/invites")]
    [EnableRateLimiting("outbound-send")]
    public async Task<IActionResult> Invite(Guid workspaceId, [FromBody] InviteWorkspaceMemberBody body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new InviteWorkspaceMemberCommand(workspaceId, body.Email, body.RoleId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>The workspace's open (not yet accepted) invites, each Pending or Expired — workspace admin
    /// or platform admin.</summary>
    [HttpGet("{workspaceId:guid}/invites")]
    public async Task<IActionResult> GetInvites(
        Guid workspaceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetWorkspaceInvitesQuery(workspaceId, page, pageSize), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Sends an open invite again: new token, fresh 7-day expiry, the old link stops working.</summary>
    [HttpPost("{workspaceId:guid}/invites/{inviteId:guid}/resend")]
    public async Task<IActionResult> ResendInvite(Guid workspaceId, Guid inviteId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ResendWorkspaceInviteCommand(workspaceId, inviteId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Cancels an open invite; its link stops working.</summary>
    [HttpDelete("{workspaceId:guid}/invites/{inviteId:guid}")]
    public async Task<IActionResult> RevokeInvite(Guid workspaceId, Guid inviteId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RevokeWorkspaceInviteCommand(workspaceId, inviteId), cancellationToken);
        return this.ToActionResult(result);
    }
}

public sealed record UpdateWorkspaceMemberRoleBody(Guid RoleId);
public sealed record InviteWorkspaceMemberBody(string Email, Guid RoleId);
public sealed record SetPasswordChangeRequiredBody(bool Required);
public sealed record SuspendWorkspaceBody(string? Reason);
public sealed record SetAllowedDomainsBody(IReadOnlyList<string> Domains);
