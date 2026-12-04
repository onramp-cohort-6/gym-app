using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaces;

/// <summary>One page of workspaces (all of them for a platform admin, the caller's own otherwise), by name; <c>Search</c> matches name or display name.</summary>
public sealed record GetWorkspacesQuery(int Page = 1, int PageSize = PageRequest.DefaultPageSize, string? Search = null)
    : IQuery<PagedResponse<WorkspaceResponse>>;

public sealed record WorkspaceResponse(
    Guid Id,
    string Name,
    bool IsActive,
    List<WorkspaceAdminSummary> Admins,
    bool IsSuspended = false,
    DateTimeOffset? SuspendedAt = null,
    string? SuspensionReason = null,
    string? DisplayName = null,
    string? LogoUrl = null,
    string? TimeZone = null,
    string? Currency = null);

/// <summary>One row per Admin-level active member — "Super Admin sees the list of all
/// workspaces with their admins".</summary>
public sealed record WorkspaceAdminSummary(Guid UserId, string? Email, string? FirstName, string? LastName);
