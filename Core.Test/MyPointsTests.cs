using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Points.Contracts;
using Core.Application.Features.Points.Queries.GetMyPoints;
using Core.Application.Features.Points.Queries.GetMyPointTransactions;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Test.Infrastructure;
using Xunit;
using DomainReason = Core.Domain.Points.PointReason;
using ContractReason = Core.Application.Features.Points.Contracts.PointReason;

namespace Core.Test;

/// <summary>M4.6-B: the member's points screen and history. Numbers match the ledger, the history pages by cursor, and another gym never shows.</summary>
[Collection("Integration")]
public sealed class MyPointsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<(Workspace Gym, User Member)> SeedAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"mp-{Uid()}", TimeZone = "Asia/Beirut" };
        var id = Guid.NewGuid();
        var member = new User
        {
            Id = id, Email = $"mp-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Users.Add(member);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"GymSettings\" (\"WorkspaceId\", \"JoinCode\", \"CheckInQrToken\", \"CheckInRadiusMeters\", \"JoinCodeActive\", \"JoinRequiresApproval\", \"DeclineWaitDays\", \"PartnerRequestExpiryDays\", \"DailyPointCap\") " +
            "VALUES ({0}, {1}, {2}, 150, true, true, 14, 7, 10000)", gym.Id, Uid()[..8], Uid());
        return (gym, member);
    }

    private static async Task EarnAsync(TestContext ctx, Workspace gym, User member, int points, DateTimeOffset at, DomainReason reason = DomainReason.Rule, string? note = null)
        => Assert.True((await ctx.Get<IPointsLedger>().EarnAsync(new PointsEarnRequest(
            gym.Id, member.Id, points, reason, Guid.NewGuid().ToString(), at, new DateOnly(2026, 12, 23), Note: note, CountsTowardCap: false))).IsSuccess);

    /// <summary>A member with no points yet sees zeros at level 1, with the next level and the week target.</summary>
    [Fact]
    public async Task A_new_member_sees_zeros()
    {
        var (gym, member) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);

        var result = await ctx.Sender.Send(new GetMyPointsQuery());

        var summary = result.Value!;
        Assert.Equal((0, 0, 1, 0, 3), (summary.Balance, summary.LifetimePoints, summary.Level.Number, summary.WeekVisits, summary.WeekTarget));
        Assert.Equal(2, summary.NextLevel!.Number);
        Assert.Equal(500, summary.PointsToNextLevel);
        Assert.Null(summary.ActiveDoubleWindow);
    }

    /// <summary>The summary matches the ledger: balance after a spend, lifetime points, level, the enabled weekly bonuses and a running window.</summary>
    [Fact]
    public async Task Summary_matches_the_ledger_rules_and_window()
    {
        var (gym, member) = await SeedAsync();
        await using (var db = SeedDb())
        {
            db.PointRules.AddRange(
                new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = PointRuleCodes.Streak4, Points = 40, CreatedAt = DateTimeOffset.UtcNow },
                new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = PointRuleCodes.Visit6, Points = 100, IsEnabled = false, CreatedAt = DateTimeOffset.UtcNow });
            db.DoublePointsWindows.Add(new DoublePointsWindow
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Holiday", StartsAt = DateTimeOffset.UtcNow.AddDays(-1),
                EndsAt = DateTimeOffset.UtcNow.AddDays(1), Multiplier = 2, CreatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        await EarnAsync(ctx, gym, member, 600, DateTimeOffset.UtcNow.AddDays(-30));
        await ctx.Get<IPointsLedger>().SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 150, DomainReason.ShopSpend, Guid.NewGuid().ToString(), DateTimeOffset.UtcNow));

        var summary = (await ctx.Sender.Send(new GetMyPointsQuery())).Value!;

        Assert.Equal((450, 600, 2, 3), (summary.Balance, summary.LifetimePoints, summary.Level.Number, summary.NextLevel!.Number));
        Assert.Equal(1400, summary.PointsToNextLevel);
        Assert.Equal([new WeekBonusDto(4, 40)], summary.WeekBonuses);
        Assert.Equal(("Holiday", 2), (summary.ActiveDoubleWindow!.Name, summary.ActiveDoubleWindow.Multiplier));
    }

    /// <summary>History is newest first, pages by cursor without gaps or repeats, filters earned or spent, and keeps cap and multiplier fields.</summary>
    [Fact]
    public async Task History_pages_by_cursor_and_filters_direction()
    {
        var (gym, member) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var start = DateTimeOffset.UtcNow.AddDays(-10);
        for (var i = 0; i < 5; i++)
            await EarnAsync(ctx, gym, member, 10 + i, start.AddHours(i));
        await ctx.Get<IPointsLedger>().SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 20, DomainReason.ShopSpend, Guid.NewGuid().ToString(), start.AddHours(10), Note: "Protein shake x2"));

        var first = (await ctx.Sender.Send(new GetMyPointTransactionsQuery(null, null, 4))).Value!;
        var second = (await ctx.Sender.Send(new GetMyPointTransactionsQuery(null, first.NextCursor, 4))).Value!;

        Assert.Equal(4, first.Items.Count);
        Assert.NotNull(first.NextCursor);
        Assert.Equal(2, second.Items.Count);
        Assert.Null(second.NextCursor);
        var all = first.Items.Concat(second.Items).ToList();
        Assert.Equal(6, all.Select(i => i.Id).Distinct().Count());
        Assert.Equal(all.OrderByDescending(i => i.OccurredAt).Select(i => i.Id), all.Select(i => i.Id));
        Assert.Equal((-20, ContractReason.ShopSpend, "Shop reservation", "Protein shake x2"), (all[0].Points, all[0].Reason, all[0].Title, all[0].Detail));

        var spent = (await ctx.Sender.Send(new GetMyPointTransactionsQuery(PointDirection.Spent, null, null))).Value!;
        var earned = (await ctx.Sender.Send(new GetMyPointTransactionsQuery(PointDirection.Earned, null, null))).Value!;
        Assert.Single(spent.Items);
        Assert.Equal(5, earned.Items.Count);
    }

    /// <summary>A cursor nobody issued is 422, and another gym's rows or another member's rows never appear.</summary>
    [Fact]
    public async Task Bad_cursor_is_refused_and_other_rows_are_hidden()
    {
        var (gym, member) = await SeedAsync();
        var (otherGym, other) = await SeedAsync();
        await using var otherCtx = As(other.Id, other.Email!, workspaceId: otherGym.Id);
        await EarnAsync(otherCtx, otherGym, other, 99, DateTimeOffset.UtcNow);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        Assert.Empty((await ctx.Sender.Send(new GetMyPointTransactionsQuery(null, null, null))).Value!.Items);
        Assert.Equal("Cursor.Invalid", (await ctx.Sender.Send(new GetMyPointTransactionsQuery(null, "not-a-cursor", null))).Error.Code);
    }
}
