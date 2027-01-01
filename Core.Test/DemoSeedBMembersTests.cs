using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Core.Application.Common.Interfaces;
using Core.Domain.Ai;
using Core.Domain.Chat;
using Core.Domain.CheckIns;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Domain.Shop;
using Core.Infrastructure.Identity;
using Core.Infrastructure.Persistence;
using Core.Infrastructure.Persistence.Demo;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Demo seed B, the members' and partners' side (#237): check-ins with lapsed members, a points ledger that adds up, every badge,
/// the shop, notifications, train-together requests, partnerships with direct chats and buddy suggestions. Each test works in its
/// own fresh database and runs the demo seeds in the order the application does.
/// </summary>
[Collection("Integration")]
public sealed class DemoSeedBMembersTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly DateTimeOffset Monday = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero); // 12:00 in Beirut

    private static string NewPassword() => "Dm-" + Guid.NewGuid().ToString("N") + "!aA1";

    private sealed class FreshDb(string connectionString, Func<Task> drop) : IAsyncDisposable
    {
        public CoreDbContext Open(ITenantScope? scope = null)
            => new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(connectionString).Options, scope);

        public async ValueTask DisposeAsync() => await drop();
    }

    private async Task<FreshDb> FreshDbAsync()
    {
        var name = $"demob_{Uid()}";
        await ExecOnServerAsync($"CREATE DATABASE \"{name}\"");
        var cs = new NpgsqlConnectionStringBuilder(pg.ConnectionString) { Database = name }.ConnectionString;
        var fresh = new FreshDb(cs, () => ExecOnServerAsync($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)"));
        await using (var db = fresh.Open())
            await db.Database.MigrateAsync();
        return fresh;
    }

    private async Task ExecOnServerAsync(string sql)
    {
        var cs = new NpgsqlConnectionStringBuilder(pg.ConnectionString) { Database = "postgres", Pooling = false }.ConnectionString;
        await using var conn = new NpgsqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Runs every demo seed in the order of <c>DemoDataStartup</c>. Returns what the two seeds of #237 created.</summary>
    private static async Task<(DemoSeedResult Members, DemoSeedResult Partners)> RunAllAsync(FreshDb fresh, DateTimeOffset now)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        await using var db = fresh.Open(scope);
        var logger = NullLogger.Instance;
        await DemoDataSeeder.RunAsync(db, scope, new PasswordHasher(), NewPassword(), now, logger);
        await DemoBookingSeeder.RunAsync(db, scope, now, logger);
        await DemoSeedBSeeder.RunAsync(db, scope, now, logger);
        var members = await DemoSeedBMembersSeeder.RunAsync(db, scope, now, logger);
        var partners = await DemoSeedBPartnersSeeder.RunAsync(db, scope, now, logger);
        return (members, partners);
    }

    private static Guid Member(int number) => DemoIds.For($"user:{DemoIds.MemberEmail(DemoIds.Gyms[0], number)}");

    /// <summary>60 days of check-ins, eight lapsed members (23 to 30) and a member who has not checked in yet.</summary>
    [Fact]
    public async Task Check_ins_cover_sixty_days_with_eight_lapsed_members()
    {
        await using var fresh = await FreshDbAsync();
        await RunAllAsync(fresh, Monday);

        await using var db = fresh.Open();
        var gymId = DemoIds.GymId(DemoIds.Gyms[0]);
        var accepted = await db.CheckIns.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.WorkspaceId == gymId && c.Status == CheckInStatus.Accepted).ToListAsync();
        var today = new DateOnly(2026, 12, 28);
        Assert.True(accepted.Min(c => c.LocalDate) <= today.AddDays(-60));
        Assert.True(accepted.Count > 500, $"only {accepted.Count} check-ins");

        var lapsed = accepted.GroupBy(c => c.UserId).Where(g => g.Max(c => c.LocalDate) < today.AddDays(-14)).Select(g => g.Key).ToHashSet();
        Assert.Equal(Enumerable.Range(23, 8).Select(Member).ToHashSet(), lapsed);
        Assert.DoesNotContain(accepted, c => c.UserId == Member(DemoIds.ReferralWaitingMemberNumber));
        Assert.DoesNotContain(accepted, c => c.UserId == Member(1) && c.LocalDate == today);

        // Refused attempts and staff corrections are kept as history.
        var all = await db.CheckIns.IgnoreQueryFilters().AsNoTracking().Where(c => c.WorkspaceId == gymId).ToListAsync();
        Assert.Equal(6, all.Count(c => c.Status == CheckInStatus.Refused));
        Assert.Equal(3, all.Count(c => c.Method == CheckInMethod.StaffCorrection));
    }

    /// <summary>Balances equal the ledger sum, levels follow lifetime points and every one of the eight badges is earned.</summary>
    [Fact]
    public async Task Ledgers_add_up_and_every_badge_is_earned()
    {
        await using var fresh = await FreshDbAsync();
        await RunAllAsync(fresh, Monday);

        await using var db = fresh.Open();
        var gymId = DemoIds.GymId(DemoIds.Gyms[0]);
        var ledger = await db.PointTransactions.IgnoreQueryFilters().AsNoTracking().Where(t => t.WorkspaceId == gymId).ToListAsync();
        var points = await db.MemberPoints.IgnoreQueryFilters().AsNoTracking().Where(m => m.WorkspaceId == gymId).ToListAsync();
        Assert.True(points.Count >= 29);
        foreach (var row in points)
        {
            var mine = ledger.Where(t => t.UserId == row.UserId).ToList();
            Assert.Equal(mine.Sum(t => t.Points), row.Balance);
            Assert.Equal(mine.Where(t => t.Points > 0 && t.Reason != PointReason.ShopRefund).Sum(t => t.Points), row.LifetimePoints);
            Assert.Equal(PointsCatalog.Levels.Last(l => row.LifetimePoints >= l.MinLifetimePoints).LevelNumber, row.LevelNumber);
            Assert.True(row.Balance >= 0);
        }

        Assert.Equal(ledger.Count, ledger.Select(t => t.IdempotencyKey).Distinct().Count());
        foreach (var reason in new[] { PointReason.Rule, PointReason.ShopSpend, PointReason.ShopRefund, PointReason.ChallengeBonus })
            Assert.Contains(ledger, t => t.Reason == reason);
        Assert.Contains(ledger, t => t.Multiplier == 2m); // the double-points weekend
        Assert.Contains(ledger, t => t.IdempotencyKey.StartsWith("comeback:"));

        var earned = await db.UserBadges.IgnoreQueryFilters().AsNoTracking().Where(b => b.WorkspaceId == gymId).Select(b => b.BadgeId).Distinct().ToListAsync();
        Assert.Equal(PointsCatalog.Badges.Select(b => b.Id).Order(), earned.Order());
    }

    /// <summary>Four categories, twelve products, reservations in all four states and a gym counter that moved on.</summary>
    [Fact]
    public async Task Shop_has_products_and_reservations_in_every_state()
    {
        await using var fresh = await FreshDbAsync();
        await RunAllAsync(fresh, Monday);

        await using var db = fresh.Open();
        var gymId = DemoIds.GymId(DemoIds.Gyms[0]);
        Assert.Equal(4, await db.ShopCategories.IgnoreQueryFilters().CountAsync(c => c.WorkspaceId == gymId));
        var items = await db.ShopItems.IgnoreQueryFilters().AsNoTracking().Where(i => i.WorkspaceId == gymId).ToListAsync();
        Assert.Equal(12, items.Count);
        Assert.Contains(items, i => i.TrackStock && i.StockQuantity == 0);
        Assert.All(items.Where(i => i.TrackStock), i => Assert.True(i.StockQuantity >= 0));

        var reservations = await db.ShopReservations.IgnoreQueryFilters().AsNoTracking().Where(r => r.WorkspaceId == gymId).ToListAsync();
        foreach (var status in Enum.GetValues<ShopReservationStatus>())
            Assert.Contains(reservations, r => r.Status == status);
        Assert.Contains(reservations, r => r.PayWith == ShopPayWith.Points && r.SpendTransactionId is not null);
        Assert.Contains(reservations, r => r.PayWith == ShopPayWith.Counter);
        var settings = await db.GymSettings.IgnoreQueryFilters().AsNoTracking().SingleAsync(s => s.WorkspaceId == gymId);
        Assert.Equal(reservations.Max(r => r.ReservationNumber) + 1, settings.NextReservationNumber);
    }

    /// <summary>Every active member has a few notifications.</summary>
    [Fact]
    public async Task Every_member_has_a_few_notifications()
    {
        await using var fresh = await FreshDbAsync();
        await RunAllAsync(fresh, Monday);

        await using var db = fresh.Open();
        var gymId = DemoIds.GymId(DemoIds.Gyms[0]);
        var counts = await db.UserNotifications.IgnoreQueryFilters().AsNoTracking().Where(n => n.WorkspaceId == gymId)
            .GroupBy(n => n.UserId).Select(g => new { User = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.User, x => x.Count);
        foreach (var number in Enumerable.Range(1, 30))
            Assert.True(counts.GetValueOrDefault(Member(number)) >= 3, $"member {number} has {counts.GetValueOrDefault(Member(number))} notifications");
    }

    /// <summary>Requests in every status, three partnerships with chats, a read-only chat for the ended one and suggestions in all four states.</summary>
    [Fact]
    public async Task Partnerships_requests_and_buddy_suggestions_are_seeded()
    {
        await using var fresh = await FreshDbAsync();
        await RunAllAsync(fresh, Monday);

        await using var db = fresh.Open();
        var gymId = DemoIds.GymId(DemoIds.Gyms[0]);
        var requests = await db.TrainTogetherRequests.IgnoreQueryFilters().AsNoTracking().Where(r => r.WorkspaceId == gymId).ToListAsync();
        foreach (var status in Enum.GetValues<TrainTogetherStatus>())
            Assert.Contains(requests, r => r.Status == status);
        Assert.Contains(requests, r => r.Status == TrainTogetherStatus.Pending && r.TargetUserId == Member(1));

        var partnerships = await db.Partnerships.IgnoreQueryFilters().AsNoTracking().Where(p => p.WorkspaceId == gymId).ToListAsync();
        Assert.Equal(3, partnerships.Count);
        Assert.Equal(2, partnerships.Count(p => p.Status == PartnershipState.Active));
        foreach (var partnership in partnerships)
        {
            var conversation = await db.Conversations.IgnoreQueryFilters().AsNoTracking().SingleAsync(c => c.Id == partnership.ConversationId);
            Assert.Equal(ConversationType.Direct, conversation.Type);
            Assert.Equal(partnership.Status == PartnershipState.Ended ? ConversationStatus.ReadOnly : ConversationStatus.Open, conversation.Status);
            Assert.Equal(Conversation.DirectKeyFor(partnership.UserAId, partnership.UserBId), conversation.DirectKey);
            Assert.True(await db.Messages.IgnoreQueryFilters().CountAsync(m => m.ConversationId == conversation.Id) >= 8);
            Assert.Equal(2, await db.ConversationParticipants.IgnoreQueryFilters().CountAsync(p => p.ConversationId == conversation.Id));
        }

        var suggestions = await db.BuddySuggestions.IgnoreQueryFilters().AsNoTracking().Where(s => s.WorkspaceId == gymId).ToListAsync();
        foreach (var status in Enum.GetValues<BuddySuggestionStatus>())
            Assert.Contains(suggestions, s => s.Status == status);
    }

    /// <summary>A second run on the same day adds nothing.</summary>
    [Fact]
    public async Task A_second_run_adds_nothing()
    {
        await using var fresh = await FreshDbAsync();
        var (members, partners) = await RunAllAsync(fresh, Monday);
        Assert.True(members.Created > 1500, $"only {members.Created} member rows");
        Assert.True(partners.Created > 50, $"only {partners.Created} partner rows");

        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        await using var db = fresh.Open(scope);
        var again = await DemoSeedBMembersSeeder.RunAsync(db, scope, Monday, NullLogger.Instance);
        var againPartners = await DemoSeedBPartnersSeeder.RunAsync(db, scope, Monday, NullLogger.Instance);
        Assert.Equal(0, again.Created);
        Assert.Equal(0, againPartners.Created);
    }

    /// <summary>
    /// Rows written by the live app (random ids, same unique keys) never make the next start fail: the seed skips a ledger key
    /// and a badge that are already stored.
    /// </summary>
    [Fact]
    public async Task A_run_after_live_activity_does_not_fail_or_duplicate()
    {
        await using var fresh = await FreshDbAsync();
        await RunAllAsync(fresh, Monday);
        var gymId = DemoIds.GymId(DemoIds.Gyms[0]);
        var user = Member(1);
        var badge = PointsCatalog.Badges.First();
        int ledgerBefore;
        await using (var db = fresh.Open())
        {
            db.ChangeTracker.Clear();
            var seededKey = await db.PointTransactions.IgnoreQueryFilters().Where(t => t.WorkspaceId == gymId && t.UserId == user)
                .Select(t => t.IdempotencyKey).FirstAsync();
            var seeded = await db.PointTransactions.IgnoreQueryFilters().AsNoTracking().FirstAsync(t => t.IdempotencyKey == seededKey);
            // The same key under another id, as a live check-in would write it after its row was removed and made again.
            db.PointTransactions.Remove(await db.PointTransactions.IgnoreQueryFilters().FirstAsync(t => t.Id == seeded.Id));
            db.PointTransactions.Add(new PointTransaction
            {
                Id = Guid.NewGuid(), WorkspaceId = gymId, UserId = user, Points = seeded.Points, Reason = seeded.Reason,
                IdempotencyKey = seededKey, OccurredAt = seeded.OccurredAt, CreatedBy = "live",
            });
            var held = await db.UserBadges.IgnoreQueryFilters().Where(b => b.WorkspaceId == gymId && b.UserId == user && b.BadgeId == badge.Id).ToListAsync();
            db.UserBadges.RemoveRange(held);
            db.UserBadges.Add(new UserBadge { Id = Guid.NewGuid(), WorkspaceId = gymId, UserId = user, BadgeId = badge.Id, AwardedAt = Monday, CreatedBy = "live" });
            await db.SaveChangesAsync();
            ledgerBefore = await db.PointTransactions.IgnoreQueryFilters().CountAsync(t => t.WorkspaceId == gymId);
        }

        await RunAllAsync(fresh, Monday);

        await using var check = fresh.Open();
        Assert.Equal(ledgerBefore, await check.PointTransactions.IgnoreQueryFilters().CountAsync(t => t.WorkspaceId == gymId));
        Assert.Equal(1, await check.UserBadges.IgnoreQueryFilters().CountAsync(b => b.WorkspaceId == gymId && b.UserId == user && b.BadgeId == badge.Id));
    }

    /// <summary>
    /// A start on a later day leaves the finished challenge, its ranks and the lapsed members as they were; it only adds new days.
    /// </summary>
    [Fact]
    public async Task A_run_on_a_later_day_keeps_finished_history()
    {
        await using var fresh = await FreshDbAsync();
        await RunAllAsync(fresh, Monday);
        var gymId = DemoIds.GymId(DemoIds.Gyms[0]);

        async Task<(List<(Guid, int?, int)> Challenge, List<(Guid, DateOnly)> Lapsed)> Snapshot()
        {
            await using var db = fresh.Open();
            var challenge = (await db.ChallengeParticipants.IgnoreQueryFilters().AsNoTracking().Where(p => p.WorkspaceId == gymId).ToListAsync())
                .Select(p => (p.UserId, p.FinalRank, p.Score)).OrderBy(x => x.UserId).ToList();
            var lapsedIds = Enumerable.Range(23, 8).Select(Member).ToList();
            var last = (await db.CheckIns.IgnoreQueryFilters().AsNoTracking()
                    .Where(c => c.WorkspaceId == gymId && c.Status == CheckInStatus.Accepted && lapsedIds.Contains(c.UserId)).ToListAsync())
                .GroupBy(c => c.UserId).Select(g => (g.Key, g.Max(c => c.LocalDate))).OrderBy(x => x.Key).ToList();
            return (challenge, last);
        }

        var before = await Snapshot();
        Assert.NotEmpty(before.Challenge);
        foreach (var days in new[] { 1, 30 })
        {
            var scope = new TenantScope(NullLogger<TenantScope>.Instance);
            await using (var db = fresh.Open(scope))
                await DemoSeedBMembersSeeder.RunAsync(db, scope, Monday.AddDays(days), NullLogger.Instance);
            var after = await Snapshot();
            Assert.Equal(before.Challenge, after.Challenge);
            Assert.Equal(before.Lapsed, after.Lapsed);
        }

        await using var final = fresh.Open();
        var ranks = await final.ChallengeParticipants.IgnoreQueryFilters().Where(p => p.WorkspaceId == gymId).Select(p => p.FinalRank).ToListAsync();
        Assert.Equal(ranks.Count, ranks.Distinct().Count());
    }
}
