using Core.Application.Common.Cqrs;
using Core.Application.Features.Auth.Queries.GetMyWorkspaces;

namespace Core.Application.Features.Auth.Queries.GetUserWorkspaces;

/// <summary>SuperAdmin-only — "click on any user, see his workspaces and if he is admin or
/// member or whatever his role". Same response shape as <c>GetMyWorkspacesQuery</c>, just for an
/// arbitrary target user instead of the caller.</summary>
public sealed record GetUserWorkspacesQuery(Guid UserId) : IQuery<IReadOnlyList<WorkspaceMembershipResponse>>;
