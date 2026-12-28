using Core.Application.Common.Models;
using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>How <see cref="IWorkspaceMembershipRepository.EndActiveMembershipAsync"/> ended.</summary>
public enum MembershipEndResult
{
    Ended,

    /// <summary>The person has no Active row in the gym (already left, never active, or removed by someone else a moment ago).</summary>
    NotActive,

    /// <summary>The row is the gym's last active Admin.</summary>
    LastAdmin,
}

/// <summary>What the directory request limits are checked against.</summary>
public sealed record DirectoryRequestCounts(int Recent, bool RejectedRecently, int Waiting);

public interface IWorkspaceMembershipRepository
{
    /// <summary>All active memberships for a user, with Workspace and Role loaded — powers the
    /// workspace switcher (<c>GetMyWorkspacesQuery</c>) and the SuperAdmin "this user's
    /// workspaces" view (<c>GetUserWorkspacesQuery</c>).</summary>
    Task<List<WorkspaceMembership>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The same memberships as <see cref="GetByUserIdAsync"/> (by workspace name, then workspace id) as one slim
    /// no-tracking projection: only the columns the workspace switcher shows, no entity graph. Powers <c>GetMyWorkspacesQuery</c>.
    /// </summary>
    /// <param name="userId">The person.</param>
    /// <param name="includePending">Also the gyms where the join request still waits for staff (Status Pending). Only the member's own switcher asks for them; every other caller sees active memberships only.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    Task<List<MyWorkspaceRow>> ListMyWorkspacesAsync(Guid userId, bool includePending = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// The specific membership a switch-workspace call is verifying against. When the user also has old Rejected or
    /// Left rows in that workspace, the Active row wins, then the Pending one, then the newest.
    /// </summary>
    Task<WorkspaceMembership?> GetAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>Tracked, with User and Role loaded — every workspace-scoped member mutation
    /// (remove, change role, leave, delete-workspace cascade) fetches the full member list this
    /// way so it can both find the target row and count remaining admins in one query.</summary>
    Task<List<WorkspaceMembership>> GetByWorkspaceIdAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Read-only page of a workspace's members (User and Role loaded, oldest first, then user id) and the total number of
    /// members matching <paramref name="search"/> (case-insensitive on email, username, first and last name).
    /// For the admin members list only: member mutations need the tracked, complete <see cref="GetByWorkspaceIdAsync"/>.
    /// </summary>
    Task<(List<WorkspaceMembership> Items, int TotalCount)> ListPagedByWorkspaceIdAsync(Guid workspaceId, string? search, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>
    /// For each user in <paramref name="userIds"/>, the first (by workspace name) OTHER active workspace they belong to,
    /// in one query. Users with no other workspace are absent from the result.
    /// </summary>
    Task<Dictionary<Guid, Guid>> GetFallbackWorkspaceIdsAsync(IReadOnlyCollection<Guid> userIds, Guid excludedWorkspaceId, CancellationToken cancellationToken = default);

    /// <summary>Every active Admin-level (Role.Level &lt;= 1) membership a user holds, Workspace
    /// included — used to cascade-deactivate/reactivate workspaces when the user is
    /// deactivated/reactivated.</summary>
    Task<List<WorkspaceMembership>> GetActiveAdminMembershipsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Every active Admin-level membership across a set of workspaces, User included —
    /// powers the SuperAdmin "all workspaces with their admins" list.</summary>
    Task<List<WorkspaceMembership>> GetAdminsByWorkspaceIdsAsync(IEnumerable<Guid> workspaceIds, CancellationToken cancellationToken = default);

    Task<bool> ExistsForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>True when the user holds an active membership in a Managed workspace (password-only forced change applies).</summary>
    Task<bool> HasActiveMembershipInManagedWorkspaceAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Distinct ids of active, non-deleted users holding an active membership in any
    /// of <paramref name="workspaceIds"/> — the membership-based recipient/scope set that
    /// replaces <c>UserRepository.GetActiveUserIdsByWorkspaceIdsAsync</c>'s legacy
    /// <c>User.WorkspaceId</c> mirror lookups (Stage A batches A3/A4).</summary>
    Task<List<Guid>> GetActiveUserIdsByWorkspaceIdsAsync(IEnumerable<Guid> workspaceIds, CancellationToken cancellationToken = default);

    /// <summary>Distinct ids of users who share at least one active workspace membership with
    /// <paramref name="userId"/> — the Users page's "connections" scope for a non-SuperAdmin
    /// caller (replaces workspace-hierarchy visibility). Pass <paramref name="workspaceId"/> to
    /// narrow "shares a workspace with me" down to "shares specifically this one" (the Users
    /// page's workspace filter).</summary>
    Task<List<Guid>> GetConnectedUserIdsAsync(Guid userId, Guid? workspaceId, CancellationToken cancellationToken = default);

    void Add(WorkspaceMembership membership);
    void Remove(WorkspaceMembership membership);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a membership added in this request. False when the partial unique index (one Pending or Active row per user
    /// and workspace) refused it because another request got there first; nothing was stored then.
    /// </summary>
    Task<bool> TrySaveNewMembershipAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Decides a join request in one conditional update: only a Pending row of this user in this workspace changes, so two
    /// decisions at once cannot both win. Returns the rows changed (0 or 1).
    /// </summary>
    Task<int> DecideJoinAsync(
        Guid workspaceId, Guid userId, MembershipStatus newStatus, Guid decidedByUserId, DateTimeOffset now,
        CancellationToken cancellationToken = default);

    /// <summary>True when the user has any membership row, in any status, in the workspace.</summary>
    Task<bool> HasAnyAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The waiting joins of one person in every gym, newest first, with the workspace loaded.</summary>
    Task<List<WorkspaceMembership>> ListPendingByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Withdraws a waiting join: one conditional update of the person's own Pending row, so against a concurrent approve
    /// or reject exactly one wins. Returns the number of rows changed (0 or 1).
    /// </summary>
    Task<int> CancelPendingAsync(Guid membershipId, Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>The gym of one of the person's own rows, whatever its status; null for anyone else's or an unknown id.</summary>
    Task<Guid?> GetWorkspaceIdOfOwnAsync(Guid membershipId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// For the request limits: the person's directory requests made since <paramref name="recentSince"/> (any status),
    /// whether this gym rejected them since <paramref name="rejectedSince"/>, and their waiting directory requests in all gyms.
    /// </summary>
    Task<DirectoryRequestCounts> GetDirectoryRequestCountsAsync(
        Guid userId, Guid workspaceId, DateTimeOffset recentSince, DateTimeOffset rejectedSince, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends the Active membership of the gym (Status Left, IsActive false, LeftAt, optionally ContentHiddenAt and who asked for it) in one
    /// conditional update, so two parallel removals end it once. A gym lock keeps two removals from taking the last two Admins together. Call it
    /// inside a transaction (<c>ISessionRepository.RunExclusiveAsync</c>); it saves at once.
    /// </summary>
    Task<MembershipEndResult> EndActiveMembershipAsync(
        Guid workspaceId, Guid userId, DateTimeOffset now, bool hideContent, bool byMember, CancellationToken cancellationToken = default);

    /// <summary>
    /// True when the person is still an Active member of the gym, and keeps the row locked against an end of the membership until
    /// the transaction ends (<c>FOR SHARE</c>). Booking calls it inside the session lock, so a removal and a booking cannot both win.
    /// </summary>
    Task<bool> IsActiveMemberLockedAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);
}
