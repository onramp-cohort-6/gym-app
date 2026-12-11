namespace Core.Domain.Common;

/// <summary>
/// Marks an entity owned by one gym (one workspace). Every implementing table has its own
/// <see cref="WorkspaceId"/>, child tables included. <c>CoreDbContext</c> applies one global query
/// filter to every implementing type, so a query only sees rows of the session workspace.
/// Starter tables that already carry a <c>WorkspaceId</c> do not implement this marker: their
/// handlers filter explicitly (see the tenancy classification in <c>TenancyArchitectureTests</c>).
/// </summary>
public interface IGymScoped
{
    Guid WorkspaceId { get; set; }
}
