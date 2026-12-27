using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Workspaces.Commands.SetWorkspaceDomains;

public sealed class SetWorkspaceDomainsCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService) : IRequestHandler<SetWorkspaceDomainsCommand, Result<SetWorkspaceDomainsResponse>>
{
    private const int MaxDomains = 20;

    public async Task<Result<SetWorkspaceDomainsResponse>> Handle(SetWorkspaceDomainsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SetWorkspaceDomainsResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<SetWorkspaceDomainsResponse>.Failure(Error.Forbidden(
                    "Workspace.NotAdmin", "You must be an admin of this workspace to set its allowed domains."));

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<SetWorkspaceDomainsResponse>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));
        if (workspace.Kind != WorkspaceKind.Managed)
            return Result<SetWorkspaceDomainsResponse>.Failure(Error.Conflict(
                "Workspace.NotManaged", "Allowed domains exist only on Managed organisations."));

        var domains = new List<string>();
        foreach (var raw in request.Domains)
        {
            var normalized = EmailDomainRules.Normalize(raw);
            if (normalized is null)
                return Result<SetWorkspaceDomainsResponse>.Failure(Error.Validation(
                    "Workspace.InvalidDomain", $"'{raw}' is not a plain domain name (no '@', no wildcard, no path)."));
            if (!domains.Contains(normalized))
                domains.Add(normalized);
        }
        if (domains.Count > MaxDomains)
            return Result<SetWorkspaceDomainsResponse>.Failure(Error.Validation(
                "Workspace.TooManyDomains", $"At most {MaxDomains} domains."));

        workspace.AllowedDomains = domains;
        await workspaceRepository.SaveChangesAsync(cancellationToken);

        var members = await workspaceMembershipRepository.GetByWorkspaceIdAsync(request.WorkspaceId, cancellationToken);
        var flagged = domains.Count == 0
            ? 0
            : CurrentMembership.Members(members).Count(m => m.User.Email is not null && !EmailDomainRules.Allows(domains, m.User.Email));

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Workspace",
            entityId: request.WorkspaceId,
            action: "AllowedDomainsChanged",
            metadata: JsonSerializer.Serialize(new { domains, flagged }),
            cancellationToken: cancellationToken);

        return Result<SetWorkspaceDomainsResponse>.Success(new SetWorkspaceDomainsResponse(domains, flagged));
    }
}
