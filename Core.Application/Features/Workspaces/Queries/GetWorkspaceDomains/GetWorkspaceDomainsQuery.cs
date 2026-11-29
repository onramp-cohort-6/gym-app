using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceDomains;

/// <summary>
/// The allowed email domains currently saved on an organisation (platform admin or an Admin-level member).
/// <c>IsManaged</c> says whether domains apply at all (Managed organisations only); Personal ones always return an empty list.
/// </summary>
public sealed record GetWorkspaceDomainsQuery(Guid WorkspaceId) : IQuery<WorkspaceDomainsResponse>;

public sealed record WorkspaceDomainsResponse(bool IsManaged, IReadOnlyList<string> Domains);
