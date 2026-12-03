using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaces;

public sealed record GetWorkspacesQuery() : IQuery<List<WorkspaceResponse>>;

public sealed record WorkspaceResponse(
    Guid Id,
    string Name,
    bool IsActive,
    List<WorkspaceAdminSummary> Admins,
    bool IsSuspended = false,
    DateTimeOffset? SuspendedAt = null,
    string? SuspensionReason = null);

/// <summary>One row per Admin-level active member — "Super Admin sees the list of all
/// workspaces with their admins".</summary>
public sealed record WorkspaceAdminSummary(Guid UserId, string? Email, string? FirstName, string? LastName);
