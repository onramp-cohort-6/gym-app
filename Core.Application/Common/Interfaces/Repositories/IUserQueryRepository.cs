using Core.Application.Features.Users.Queries.GetUsers;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IUserQueryRepository
{
    /// <summary>Platform-admin path. <paramref name="visibleWorkspaceIds"/> restricts to users
    /// holding an active membership in any of the listed workspaces — null/empty lists all.</summary>
    Task<(List<UserListRow> Items, int TotalCount)> GetUsersInWorkspacesAsync(
        IReadOnlyCollection<Guid>? visibleWorkspaceIds,
        bool includeDeleted,
        int page,
        int pageSize,
        Guid? preferredWorkspaceId,
        Guid callerWorkspaceId,
        Guid? callerUserId,
        CancellationToken cancellationToken = default);

    Task<UserListRow?> GetUserByIdAsync(
        Guid userId,
        Guid? preferredWorkspaceId,
        Guid callerWorkspaceId,
        Guid? callerUserId,
        CancellationToken cancellationToken = default);

    /// <summary>Paged users restricted to an explicit id set — the Users page's "connections"
    /// scope for a non-platform caller (users sharing a workspace with them), as opposed to
    /// <see cref="GetUsersInWorkspacesAsync"/>'s workspace-membership scope.</summary>
    Task<(List<UserListRow> Items, int TotalCount)> GetUsersByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        bool includeDeleted,
        int page,
        int pageSize,
        Guid? preferredWorkspaceId,
        Guid callerWorkspaceId,
        Guid? callerUserId,
        CancellationToken cancellationToken = default);
}

/// <summary>Projection of a user for list/detail responses. Post-A5 the role/workspace
/// fields are filled from the chosen <see cref="Core.Domain.Identity.WorkspaceMembership"/>
/// (requested workspace → caller's current workspace → oldest active), never from a
/// column on Users — which no longer stores them.</summary>
public sealed record UserListRow(
    Guid Id,
    string? Email,
    string? FirstName,
    string? LastName,
    Guid RoleId,
    int RoleLevel,
    int? CallerRoleLevel,
    Guid? WorkspaceId,
    bool IsActive,
    bool IsDeleted,
    bool IsPlatformAdmin,
    int WorkspaceCount,
    string? ProfilePicUrl,
    string? Username,
    string? DateOfBirth,
    List<AddressResponse> Addresses,
    List<SocialLinkResponse> SocialLinks,
    List<PhoneNumberResponse> PhoneNumbers);
