using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Points.Contracts;
using PointsCatalog = Core.Domain.Points.PointsCatalog;

namespace Core.Application.Features.Points.Queries.GetLeaderboard;

public sealed class GetLeaderboardQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IGymTimeZoneProvider timeZoneProvider,
    ILeaderboardRepository leaderboards,
    IAuthCache cache) : IRequestHandler<GetLeaderboardQuery, Result<LeaderboardDto>>
{
    /// <summary>Rows on the board.</summary>
    public const int Top = 10;

    /// <summary>How long a stored ranking is used. Points saved by the ledger clear it earlier.</summary>
    public static readonly TimeSpan CacheLifetime = TimeSpan.FromSeconds(60);

    public async Task<Result<LeaderboardDto>> Handle(GetLeaderboardQuery request, CancellationToken cancellationToken)
    {
        var membershipResult = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membershipResult.IsSuccess)
            return Result<LeaderboardDto>.Failure(membershipResult.Error);
        var membership = membershipResult.Value!;
        var gymId = membership.WorkspaceId;

        // The month is the gym-local calendar month, so the board resets at local midnight, not at UTC midnight.
        DateOnly? periodStart = null, periodEnd = null;
        var window = new LeaderboardWindow(null, null);
        if (request.Period == LeaderboardPeriod.Month)
        {
            var zone = await timeZoneProvider.GetAsync(gymId, cancellationToken);
            if (!zone.IsSuccess)
                return Result<LeaderboardDto>.Failure(zone.Error);
            var today = GymTime.Today(DateTimeOffset.UtcNow, zone.Value!);
            periodStart = new DateOnly(today.Year, today.Month, 1);
            periodEnd = periodStart.Value.AddMonths(1).AddDays(-1);
            window = new LeaderboardWindow(
                GymTime.LocalDayRangeUtc(periodStart.Value, zone.Value!).StartUtc,
                GymTime.LocalDayRangeUtc(periodEnd.Value, zone.Value!).EndUtc);
        }

        var entries = await GetEntriesAsync(gymId, request.Period, periodStart, window, cancellationToken);

        var standing = await leaderboards.GetStandingAsync(gymId, membership.UserId, window, cancellationToken);
        return Result<LeaderboardDto>.Success(new LeaderboardDto(
            periodStart, periodEnd, entries, new LeaderboardMeDto(standing.Rank, standing.Points, standing.IsHidden)));
    }

    private async Task<IReadOnlyList<LeaderboardEntryDto>> GetEntriesAsync(
        Guid gymId, LeaderboardPeriod period, DateOnly? periodStart, LeaderboardWindow window, CancellationToken cancellationToken)
    {
        var key = AuthCacheKeys.Leaderboard(gymId, period == LeaderboardPeriod.Month ? "month" : "all");

        // A stored ranking is used only while it is young and belongs to the current month.
        var cached = await cache.GetAsync<CachedBoard>(key, cancellationToken);
        if (cached is not null && cached.PeriodStart == periodStart && DateTimeOffset.UtcNow - cached.StoredAt < CacheLifetime)
            return cached.Entries;

        var rows = await leaderboards.GetTopAsync(gymId, window, Top, cancellationToken);
        var entries = rows.Select(r => new LeaderboardEntryDto(
            r.Rank, r.UserId, GymMemberMapping.DisplayName(r.FirstName, r.LastName, r.Username), r.AvatarUrl,
            PointsCatalog.Levels.FirstOrDefault(l => l.LevelNumber == r.LevelNumber)?.Name ?? PointsCatalog.Levels[0].Name, r.Points)).ToList();

        await cache.SetAsync(key, new CachedBoard(periodStart, DateTimeOffset.UtcNow, entries), cancellationToken);
        return entries;
    }

    /// <summary>What is stored: the top rows, the month they belong to and when they were read.</summary>
    public sealed record CachedBoard(DateOnly? PeriodStart, DateTimeOffset StoredAt, List<LeaderboardEntryDto> Entries);
}
