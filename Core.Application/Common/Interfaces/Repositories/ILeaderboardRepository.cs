namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>The UTC range a leaderboard counts. Both bounds null means all time (lifetime points).</summary>
public sealed record LeaderboardWindow(DateTimeOffset? StartUtc, DateTimeOffset? EndUtc);

/// <summary>One ranked member before names are shaped for the response. <see cref="Rank"/> is shared by equal points.</summary>
public sealed record LeaderboardRow(int Rank, Guid UserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl, int LevelNumber, int Points);

/// <summary>The caller's own place. <see cref="Rank"/> is null when the caller is hidden or has no points in the period.</summary>
public sealed record LeaderboardStanding(int? Rank, int Points, bool IsHidden);

/// <summary>
/// Reads the leaderboards of the session gym. Only active members with the Member role who have not switched
/// <c>ShowOnLeaderboard</c> off are ranked; staff, former members and opted-out members never appear. Points are
/// counted from the ledger for a month (earned points only: spending and refunds do not count) and from
/// <c>MemberPoints.LifetimePoints</c> for all time.
/// </summary>
public interface ILeaderboardRepository
{
    /// <summary>The best <paramref name="take"/> members, highest first, equal points sharing one rank (1, 1, 3).</summary>
    Task<List<LeaderboardRow>> GetTopAsync(Guid workspaceId, LeaderboardWindow window, int take, CancellationToken cancellationToken = default);

    /// <summary>Where <paramref name="userId"/> stands, for the caller's own row.</summary>
    Task<LeaderboardStanding> GetStandingAsync(Guid workspaceId, Guid userId, LeaderboardWindow window, CancellationToken cancellationToken = default);
}
