using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Commands.CancelShopReservation;
using Core.Application.Features.Shop.Commands.CreateShopReservation;
using Core.Application.Features.Shop.Commands.FulfilShopReservation;
using Core.Application.Features.Shop.Commands.RunShopReservationExpiry;
using Core.Application.Features.Shop.Queries.GetShopReservations;
using Core.Application.Features.Shop.Queries.GetMyShopReservations;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Domain.Shop;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M6.4-B: reserving a product. Stock goes down and points are taken in the same transaction as the reservation, so
/// a refusal leaves nothing behind, parallel requests never take more stock than exists, and reservation numbers never repeat.
/// </summary>
[Collection("Integration")]
public sealed class ShopReservationsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Guid> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"res-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        db.GymSettings.Add(new GymSettings { WorkspaceId = gym.Id, JoinCode = Uid()[..8], CheckInQrToken = Uid() });
        await db.SaveChangesAsync();
        return gym.Id;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, int points = 0, Guid? roleId = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"r-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using (var db = SeedDb())
        {
            db.Users.Add(user);
            db.WorkspaceMemberships.Add(new WorkspaceMembership { Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId ?? GymRoles.MemberId, IsActive = true });
            await db.SaveChangesAsync();
        }

        if (points > 0)
        {
            await using var ctx = As(id, user.Email!, workspaceId: gymId);
            var earned = await ctx.Get<IPointsLedger>().EarnAsync(new PointsEarnRequest(
                gymId, id, points, PointReason.StaffAward, Guid.NewGuid().ToString(), DateTimeOffset.UtcNow, new DateOnly(2026, 12, 27), CountsTowardCap: false));
            Assert.True(earned.IsSuccess);
        }

        return user;
    }

    private async Task<ShopItem> SeedItemAsync(
        Guid gymId, bool trackStock = true, int? stock = 5, int? pointsPrice = 100, int max = 3, bool active = true, int validHours = 48, bool memberMayCancel = true)
    {
        var category = new ShopCategory { Id = Guid.NewGuid(), WorkspaceId = gymId, Name = $"c-{Uid()}", SortOrder = 1 };
        var item = new ShopItem
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, CategoryId = category.Id, Name = "Shake", Price = 4.5m, PointsPrice = pointsPrice,
            TrackStock = trackStock, StockQuantity = trackStock ? stock : null, MaxPerReservation = max, ReservationValidHours = validHours, IsActive = active, MemberMayCancel = memberMayCancel,
        };
        await using var db = SeedDb();
        db.ShopCategories.Add(category);
        db.ShopItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    private async Task<Core.Application.Common.Result<ReservationCreatedDto>> ReserveAsync(Guid gymId, User member, Guid itemId, int quantity, PayWith payWith)
    {
        await using var ctx = As(member.Id, member.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new CreateShopReservationCommand(new CreateReservationRequest(itemId, quantity, payWith)));
    }

    private async Task<(int? Stock, int Reservations, int Balance, int LedgerRows)> StateAsync(Guid gymId, ShopItem item, User member)
    {
        await using var db = SeedDb();
        var stock = await db.ShopItems.IgnoreQueryFilters().Where(i => i.Id == item.Id).Select(i => i.StockQuantity).SingleAsync();
        var reservations = await db.ShopReservations.IgnoreQueryFilters().CountAsync(r => r.WorkspaceId == gymId);
        var balance = await db.MemberPoints.IgnoreQueryFilters().Where(m => m.WorkspaceId == gymId && m.UserId == member.Id).Select(m => m.Balance).SingleOrDefaultAsync();
        var rows = await db.PointTransactions.IgnoreQueryFilters().CountAsync(t => t.WorkspaceId == gymId && t.UserId == member.Id && t.Reason == PointReason.ShopSpend);
        return (stock, reservations, balance, rows);
    }

    /// <summary>Paying at the counter lowers the stock, takes no points, shows the amount due and numbers the reservation R-0001, R-0002.</summary>
    [Fact]
    public async Task Counter_reservation_takes_stock_and_no_points()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 50);
        var item = await SeedItemAsync(gym, stock: 5);

        var first = await ReserveAsync(gym, member, item.Id, 2, PayWith.Counter);
        var second = await ReserveAsync(gym, member, item.Id, 1, PayWith.Counter);

        Assert.True(first.IsSuccess);
        Assert.Equal(("R-0001", ReservationStatus.Reserved, 0, 9.0m, 50), (first.Value!.ReservationNumber, first.Value.Status, first.Value.PointsSpent, first.Value.AmountDue, first.Value.Balance));
        Assert.Equal(TimeSpan.FromHours(48), first.Value.ExpiresAt - first.Value.ReservedAt);
        Assert.Equal("R-0002", second.Value!.ReservationNumber);
        Assert.Equal((2, 2, 50, 0), await StateAsync(gym, item, member));
    }

    /// <summary>Paying with points takes them in the same save: the balance, the ledger row and the link on the reservation all agree, and a product without tracked stock is never counted down.</summary>
    [Fact]
    public async Task Points_reservation_takes_points_once_and_links_the_ledger_row()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var tracked = await SeedItemAsync(gym, stock: 5, pointsPrice: 100);
        var untracked = await SeedItemAsync(gym, trackStock: false, pointsPrice: 40);

        var result = await ReserveAsync(gym, member, tracked.Id, 2, PayWith.Points);
        var other = await ReserveAsync(gym, member, untracked.Id, 1, PayWith.Points);

        Assert.True(result.IsSuccess);
        Assert.Equal((200, 0m, 300), (result.Value!.PointsSpent, result.Value.AmountDue, result.Value.Balance));
        Assert.Equal(260, other.Value!.Balance);
        Assert.Equal((3, 2, 260, 2), await StateAsync(gym, tracked, member));

        await using var db = SeedDb();
        var row = await db.ShopReservations.IgnoreQueryFilters().SingleAsync(r => r.Id == result.Value.Id);
        var spend = await db.PointTransactions.IgnoreQueryFilters().SingleAsync(t => t.Id == row.SpendTransactionId);
        Assert.Equal((-200, PointReason.ShopSpend, "ShopReservation", row.Id), (spend.Points, spend.Reason, spend.SourceType, spend.SourceId));
        Assert.Null(await db.ShopItems.IgnoreQueryFilters().Where(i => i.Id == untracked.Id).Select(i => i.StockQuantity).SingleAsync());
    }

    /// <summary>Too few points: 409 Shop.InsufficientPoints and nothing is left behind, not the stock, a reservation, a ledger row or a used number.</summary>
    [Fact]
    public async Task Insufficient_points_leaves_nothing_behind()
    {
        var gym = await SeedGymAsync();
        var poor = await SeedMemberAsync(gym, points: 150);
        var none = await SeedMemberAsync(gym);
        var item = await SeedItemAsync(gym, stock: 5, pointsPrice: 100);

        var refused = await ReserveAsync(gym, poor, item.Id, 2, PayWith.Points);
        var noRow = await ReserveAsync(gym, none, item.Id, 1, PayWith.Points);

        Assert.Equal("Shop.InsufficientPoints", refused.Error.Code);
        Assert.Equal("Shop.InsufficientPoints", noRow.Error.Code);
        Assert.Equal((5, 0, 150, 0), await StateAsync(gym, item, poor));

        // The refused tries used no number.
        var ok = await ReserveAsync(gym, poor, item.Id, 1, PayWith.Points);
        Assert.Equal("R-0001", ok.Value!.ReservationNumber);
    }

    /// <summary>Each refusal has its own code and changes nothing: unknown, switched-off and other-gym products, more than the maximum, points on a product that takes none, and a sold-out product.</summary>
    [Fact]
    public async Task Refusals_have_their_own_codes()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 1000);
        var item = await SeedItemAsync(gym, stock: 1, pointsPrice: null, max: 2);
        var off = await SeedItemAsync(gym, active: false);
        var foreign = await SeedItemAsync(otherGym);
        var soldOut = await SeedItemAsync(gym, stock: 0);

        Assert.Equal("Shop.ItemNotFound", (await ReserveAsync(gym, member, Guid.NewGuid(), 1, PayWith.Counter)).Error.Code);
        Assert.Equal("Shop.ItemNotFound", (await ReserveAsync(gym, member, off.Id, 1, PayWith.Counter)).Error.Code);
        Assert.Equal("Shop.ItemNotFound", (await ReserveAsync(gym, member, foreign.Id, 1, PayWith.Counter)).Error.Code);
        Assert.Equal("Shop.QuantityAboveMax", (await ReserveAsync(gym, member, item.Id, 3, PayWith.Counter)).Error.Code);
        Assert.Equal("Shop.PointsNotAccepted", (await ReserveAsync(gym, member, item.Id, 1, PayWith.Points)).Error.Code);
        Assert.Equal("Shop.OutOfStock", (await ReserveAsync(gym, member, soldOut.Id, 1, PayWith.Counter)).Error.Code);
        Assert.Equal("Shop.OutOfStock", (await ReserveAsync(gym, member, item.Id, 2, PayWith.Counter)).Error.Code);
        Assert.Equal("Validation.Failed", (await ReserveAsync(gym, member, item.Id, 0, PayWith.Counter)).Error.Code);
        Assert.Equal((1, 0, 1000, 0), await StateAsync(gym, item, member));
    }

    /// <summary>Five members reserve the last two units at the same moment: exactly two succeed and the stock ends at 0, never below.</summary>
    [Fact]
    public async Task Parallel_reservations_never_take_more_stock_than_exists()
    {
        var gym = await SeedGymAsync();
        var item = await SeedItemAsync(gym, stock: 2, max: 1);
        var members = new List<User>();
        for (var i = 0; i < 5; i++)
            members.Add(await SeedMemberAsync(gym));

        var results = await Task.WhenAll(members.Select(m => ReserveAsync(gym, m, item.Id, 1, PayWith.Counter)));

        Assert.Equal(2, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("Shop.OutOfStock", r.Error.Code));
        Assert.Equal((0, 2, 0, 0), await StateAsync(gym, item, members[0]));
    }

    /// <summary>Parallel reservations of an untracked product all succeed with distinct numbers 1 to N, and parallel point spends by one member cannot overdraw the balance.</summary>
    [Fact]
    public async Task Parallel_reservations_get_distinct_numbers_and_cannot_overspend()
    {
        var gym = await SeedGymAsync();
        var untracked = await SeedItemAsync(gym, trackStock: false);
        var members = new List<User>();
        for (var i = 0; i < 6; i++)
            members.Add(await SeedMemberAsync(gym));

        var counter = await Task.WhenAll(members.Select(m => ReserveAsync(gym, m, untracked.Id, 1, PayWith.Counter)));
        Assert.All(counter, r => Assert.True(r.IsSuccess));
        Assert.Equal(Enumerable.Range(1, 6).Select(n => $"R-{n:D4}"), counter.Select(r => r.Value!.ReservationNumber).Order());

        var rich = await SeedMemberAsync(gym, points: 250);
        var spends = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ReserveAsync(gym, rich, untracked.Id, 1, PayWith.Points)));
        Assert.Equal(2, spends.Count(r => r.IsSuccess));
        Assert.All(spends.Where(r => !r.IsSuccess), r => Assert.Equal("Shop.InsufficientPoints", r.Error.Code));
        Assert.Equal((null, 8, 50, 2), await StateAsync(gym, untracked, rich));
    }

    /// <summary>The gym's numbers are its own: a second gym starts again at R-0001.</summary>
    [Fact]
    public async Task Numbers_count_per_gym()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var a = await SeedMemberAsync(gym);
        var b = await SeedMemberAsync(other);
        var itemA = await SeedItemAsync(gym);
        var itemB = await SeedItemAsync(other);

        await ReserveAsync(gym, a, itemA.Id, 1, PayWith.Counter);
        Assert.Equal("R-0001", (await ReserveAsync(other, b, itemB.Id, 1, PayWith.Counter)).Value!.ReservationNumber);
    }

    /// <summary>An older gym with no settings row still takes reservations (the row is made on the way).</summary>
    [Fact]
    public async Task A_gym_without_a_settings_row_still_numbers_reservations()
    {
        var gym = await SeedGymAsync();
        await using (var db = SeedDb())
            await db.Database.ExecuteSqlRawAsync("DELETE FROM \"GymSettings\" WHERE \"WorkspaceId\" = {0}", gym);
        var member = await SeedMemberAsync(gym);
        var item = await SeedItemAsync(gym);

        Assert.Equal("R-0001", (await ReserveAsync(gym, member, item.Id, 1, PayWith.Counter)).Value!.ReservationNumber);
    }

    /// <summary>A gym with no settings row: two first reservations at the same moment both succeed and get different numbers (the loser of the insert reads the winner's row).</summary>
    [Fact]
    public async Task Two_first_reservations_in_a_gym_without_settings_both_succeed()
    {
        var gym = await SeedGymAsync();
        await using (var db = SeedDb())
            await db.GymSettings.IgnoreQueryFilters().Where(g => g.WorkspaceId == gym).ExecuteDeleteAsync();
        var a = await SeedMemberAsync(gym);
        var b = await SeedMemberAsync(gym);
        var item = await SeedItemAsync(gym, stock: 5);

        var results = await Task.WhenAll(ReserveAsync(gym, a, item.Id, 1, PayWith.Counter), ReserveAsync(gym, b, item.Id, 1, PayWith.Counter));

        Assert.All(results, r => Assert.True(r.IsSuccess, r.IsSuccess ? null : r.Error.Code));
        Assert.Equal(2, results.Select(r => r.Value!.ReservationNumber).Distinct().Count());
    }
    private async Task<Core.Application.Common.Result<ReservationCancelledDto>> CancelAsync(Guid gymId, User member, Guid reservationId)
    {
        await using var ctx = As(member.Id, member.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new CancelShopReservationCommand(reservationId));
    }

    private async Task<Core.Application.Common.Result<CursorPage<MyReservationDto>>> ListMineAsync(
        Guid gymId, User member, ReservationView view, string? cursor = null, int? take = null)
    {
        await using var ctx = As(member.Id, member.Email!, workspaceId: gymId);
        return await ctx.Sender.Send(new GetMyShopReservationsQuery(view, cursor, take));
    }

    /// <summary>M6.5-B: cancelling a points reservation puts the stock and the points back once, and a second cancel is refused without changing anything.</summary>
    [Fact]
    public async Task Member_cancel_returns_stock_and_points_once()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var item = await SeedItemAsync(gym, stock: 5, pointsPrice: 100);
        var reserved = await ReserveAsync(gym, member, item.Id, 2, PayWith.Points);
        Assert.Equal((3, 300), ((await StateAsync(gym, item, member)).Stock, reserved.Value!.Balance));

        var cancelled = await CancelAsync(gym, member, reserved.Value.Id);
        var again = await CancelAsync(gym, member, reserved.Value.Id);

        Assert.True(cancelled.IsSuccess);
        Assert.Equal((ReservationStatus.Cancelled, 200, 500), (cancelled.Value!.Status, cancelled.Value.PointsReturned, cancelled.Value.Balance));
        Assert.Equal("Shop.ReservationNotOpen", again.Error.Code);
        Assert.Equal(5, (await StateAsync(gym, item, member)).Stock);

        await using var db = SeedDb();
        var refunds = await db.PointTransactions.IgnoreQueryFilters().Where(t => t.UserId == member.Id && t.Reason == PointReason.ShopRefund).ToListAsync();
        var refund = Assert.Single(refunds);
        Assert.Equal((200, "ShopReservation", reserved.Value.Id), (refund.Points, refund.SourceType, refund.SourceId));
        var life = await db.MemberPoints.IgnoreQueryFilters().Where(m => m.UserId == member.Id).Select(m => m.LifetimePoints).SingleAsync();
        Assert.Equal(500, life);
    }

    /// <summary>A counter reservation gives back stock only; an untracked product's stock stays empty.</summary>
    [Fact]
    public async Task Member_cancel_of_a_counter_reservation_returns_stock_and_no_points()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 50);
        var item = await SeedItemAsync(gym, stock: 5);
        var untracked = await SeedItemAsync(gym, trackStock: false);
        var tracked = await ReserveAsync(gym, member, item.Id, 2, PayWith.Counter);
        var free = await ReserveAsync(gym, member, untracked.Id, 1, PayWith.Counter);

        var first = await CancelAsync(gym, member, tracked.Value!.Id);
        var second = await CancelAsync(gym, member, free.Value!.Id);

        Assert.Equal((0, 50), (first.Value!.PointsReturned, first.Value.Balance));
        Assert.True(second.IsSuccess);
        var state = await StateAsync(gym, item, member);
        Assert.Equal((5, 50, 0), (state.Stock, state.Balance, state.LedgerRows));
        await using var db = SeedDb();
        Assert.Null(await db.ShopItems.IgnoreQueryFilters().Where(i => i.Id == untracked.Id).Select(i => i.StockQuantity).SingleAsync());
    }

    /// <summary>Another member's reservation is 404, a product with member cancel switched off is 409 CancelNotAllowed, and neither changes stock or points.</summary>
    [Fact]
    public async Task Member_cancel_refuses_someone_elses_and_switched_off_products()
    {
        var gym = await SeedGymAsync();
        var owner = await SeedMemberAsync(gym, points: 500);
        var other = await SeedMemberAsync(gym);
        var item = await SeedItemAsync(gym, stock: 5);
        var locked = await SeedItemAsync(gym, stock: 5, memberMayCancel: false);

        var mine = await ReserveAsync(gym, owner, item.Id, 1, PayWith.Points);
        var noCancel = await ReserveAsync(gym, owner, locked.Id, 1, PayWith.Points);

        Assert.Equal("Shop.ReservationNotFound", (await CancelAsync(gym, other, mine.Value!.Id)).Error.Code);
        Assert.Equal("Shop.ReservationNotFound", (await CancelAsync(gym, owner, Guid.NewGuid())).Error.Code);
        Assert.Equal("Shop.CancelNotAllowed", (await CancelAsync(gym, owner, noCancel.Value!.Id)).Error.Code);
        Assert.Equal(4, (await StateAsync(gym, item, owner)).Stock);
        Assert.Equal(4, (await StateAsync(gym, locked, owner)).Stock);
        Assert.Equal(300, (await StateAsync(gym, item, owner)).Balance);
    }

    /// <summary>A collected reservation cannot be cancelled by the member.</summary>
    [Fact]
    public async Task Member_cancel_refuses_a_reservation_that_is_not_open()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var item = await SeedItemAsync(gym, stock: 5);
        var reserved = await ReserveAsync(gym, member, item.Id, 1, PayWith.Points);
        await using (var db = SeedDb())
        {
            await db.ShopReservations.IgnoreQueryFilters().Where(r => r.Id == reserved.Value!.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ShopReservationStatus.Collected));
        }

        Assert.Equal("Shop.ReservationNotOpen", (await CancelAsync(gym, member, reserved.Value!.Id)).Error.Code);
        Assert.Equal((4, 400), ((await StateAsync(gym, item, member)).Stock, (await StateAsync(gym, item, member)).Balance));
    }

    /// <summary>Two cancels at once for one reservation: exactly one wins, stock and points come back once.</summary>
    [Fact]
    public async Task Parallel_cancels_return_stock_and_points_once()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var item = await SeedItemAsync(gym, stock: 5);
        var reserved = await ReserveAsync(gym, member, item.Id, 2, PayWith.Points);

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => CancelAsync(gym, member, reserved.Value!.Id)));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        var state = await StateAsync(gym, item, member);
        Assert.Equal((5, 500), (state.Stock, state.Balance));
    }

    /// <summary>The list shows only my reservations, newest first, Active apart from History, pages by cursor, and canCancel follows the status and the product switch.</summary>
    [Fact]
    public async Task My_reservations_list_splits_active_and_history_and_pages()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 1000);
        var other = await SeedMemberAsync(gym, points: 1000);
        var item = await SeedItemAsync(gym, stock: 20);
        var first = await ReserveAsync(gym, member, item.Id, 1, PayWith.Counter);
        var second = await ReserveAsync(gym, member, item.Id, 1, PayWith.Points);
        var third = await ReserveAsync(gym, member, item.Id, 2, PayWith.Counter);
        await ReserveAsync(gym, other, item.Id, 1, PayWith.Counter);
        await CancelAsync(gym, member, first.Value!.Id);

        var active = await ListMineAsync(gym, member, ReservationView.Active, take: 1);
        var next = await ListMineAsync(gym, member, ReservationView.Active, active.Value!.NextCursor, take: 1);
        var history = await ListMineAsync(gym, member, ReservationView.History);

        Assert.Equal(third.Value!.Id, Assert.Single(active.Value.Items).Id);
        Assert.NotNull(active.Value.NextCursor);
        var row = Assert.Single(next.Value!.Items);
        Assert.Equal((second.Value!.Id, "R-0002", PayWith.Points, 0m, true, item.Name), (row.Id, row.ReservationNumber, row.PayWith, row.AmountDue, row.CanCancel, "Shake"));
        Assert.Null(next.Value.NextCursor);
        var done = Assert.Single(history.Value!.Items);
        Assert.Equal((first.Value.Id, ReservationStatus.Cancelled, false), (done.Id, done.Status, done.CanCancel));
        Assert.Equal(4.5m, done.AmountDue);
    }

    /// <summary>A malformed cursor is a validation error, not a crash.</summary>
    [Fact]
    public async Task My_reservations_refuses_a_bad_cursor()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym);

        var result = await ListMineAsync(gym, member, ReservationView.Active, "not-a-cursor");

        Assert.False(result.IsSuccess);
    }
    /// <summary>M6.6-B: staff (front desk) hand an open reservation over; it becomes Collected with who and when, the member is told once, and a second fulfil is refused.</summary>
    [Fact]
    public async Task Fulfil_marks_collected_notifies_the_member_and_refuses_a_repeat()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var staff = await SeedMemberAsync(gym, roleId: GymRoles.FrontDeskId);
        var item = await SeedItemAsync(gym, stock: 5);
        var reserved = await ReserveAsync(gym, member, item.Id, 1, PayWith.Points);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        var done = await ctx.Sender.Send(new FulfilShopReservationCommand(reserved.Value!.Id));
        var again = await ctx.Sender.Send(new FulfilShopReservationCommand(reserved.Value.Id));

        Assert.True(done.IsSuccess);
        Assert.Equal(ReservationStatus.Collected, done.Value!.Status);
        Assert.Equal("Shop.ReservationNotOpen", again.Error.Code);
        var notice = Assert.Single(ctx.Get<CapturingGymNotifier>().Sent);
        Assert.Equal(member.Id, Assert.Single(notice.UserIds));
        Assert.Equal(("ShopReservation", reserved.Value.Id), (notice.EntityType, notice.EntityId));
        await using var db = SeedDb();
        var row = await db.ShopReservations.IgnoreQueryFilters().SingleAsync(r => r.Id == reserved.Value.Id);
        Assert.Equal((ShopReservationStatus.Collected, staff.Id), (row.Status, row.HandledByUserId));
        Assert.NotNull(row.CollectedAt);
        Assert.Equal(4, (await StateAsync(gym, item, member)).Stock);
    }

    /// <summary>A failing notifier never turns a saved fulfil into an error, and a cancelled reservation cannot be fulfilled.</summary>
    [Fact]
    public async Task Fulfil_survives_a_failing_notifier_and_refuses_a_cancelled_reservation()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var staff = await SeedMemberAsync(gym, roleId: GymRoles.FrontDeskId);
        var item = await SeedItemAsync(gym, stock: 5);
        var one = await ReserveAsync(gym, member, item.Id, 1, PayWith.Counter);
        var two = await ReserveAsync(gym, member, item.Id, 1, PayWith.Counter);
        await CancelAsync(gym, member, two.Value!.Id);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        ctx.Get<CapturingGymNotifier>().FailWith = new InvalidOperationException("push down");
        Assert.True((await ctx.Sender.Send(new FulfilShopReservationCommand(one.Value!.Id))).IsSuccess);
        Assert.Equal("Shop.ReservationNotOpen", (await ctx.Sender.Send(new FulfilShopReservationCommand(two.Value.Id))).Error.Code);
        Assert.Equal("Shop.ReservationNotFound", (await ctx.Sender.Send(new FulfilShopReservationCommand(Guid.NewGuid()))).Error.Code);
    }

    /// <summary>Staff cancel any open reservation even when the product switched member cancel off: stock and points go back to the member, the answer has no balance, the member is told, and the staff member is recorded.</summary>
    [Fact]
    public async Task Staff_cancel_returns_stock_and_points_to_the_member_and_notifies()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var staff = await SeedMemberAsync(gym, roleId: GymRoles.FrontDeskId);
        var item = await SeedItemAsync(gym, stock: 5, memberMayCancel: false);
        var reserved = await ReserveAsync(gym, member, item.Id, 2, PayWith.Points);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        var cancelled = await ctx.Sender.Send(new CancelShopReservationCommand(reserved.Value!.Id));

        Assert.True(cancelled.IsSuccess);
        Assert.Equal((ReservationStatus.Cancelled, 200, (int?)null), (cancelled.Value!.Status, cancelled.Value.PointsReturned, cancelled.Value.Balance));
        var state = await StateAsync(gym, item, member);
        Assert.Equal((5, 500), (state.Stock, state.Balance));
        Assert.Equal(member.Id, Assert.Single(Assert.Single(ctx.Get<CapturingGymNotifier>().Sent).UserIds));
        await using var db = SeedDb();
        Assert.Equal(staff.Id, await db.ShopReservations.IgnoreQueryFilters().Where(r => r.Id == reserved.Value.Id).Select(r => r.HandledByUserId).SingleAsync());
    }

    /// <summary>The counter queue lists open reservations first (oldest first), then the rest newest first, with member and handler names and a status filter; a collected one cannot be cancelled by staff.</summary>
    [Fact]
    public async Task Staff_list_orders_open_first_filters_by_status_and_names_people()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var staff = await SeedMemberAsync(gym, roleId: GymRoles.FrontDeskId);
        var item = await SeedItemAsync(gym, stock: 10);
        var a = await ReserveAsync(gym, member, item.Id, 1, PayWith.Counter);
        var b = await ReserveAsync(gym, member, item.Id, 1, PayWith.Counter);
        var c = await ReserveAsync(gym, member, item.Id, 1, PayWith.Counter);

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym);
        await ctx.Sender.Send(new FulfilShopReservationCommand(a.Value!.Id));
        var cancelledCollected = await ctx.Sender.Send(new CancelShopReservationCommand(a.Value.Id));
        await ctx.Sender.Send(new CancelShopReservationCommand(c.Value!.Id));

        var all = await ctx.Sender.Send(new GetShopReservationsQuery());
        var collected = await ctx.Sender.Send(new GetShopReservationsQuery(ReservationStatus.Collected));
        var paged = await ctx.Sender.Send(new GetShopReservationsQuery(null, 2, 2));

        Assert.Equal("Shop.ReservationNotOpen", cancelledCollected.Error.Code);
        Assert.Equal([b.Value!.Id, c.Value.Id, a.Value.Id], all.Value!.Items.Select(r => r.Id).ToArray());
        Assert.Equal(3, all.Value.TotalCount);
        var row = Assert.Single(collected.Value!.Items);
        Assert.NotNull(row.HandledByName);
        Assert.Equal((a.Value.Id, false), (row.Id, row.CanCancel));
        Assert.Equal(member.Id, row.UserId);
        Assert.Equal(a.Value.Id, Assert.Single(paged.Value!.Items).Id);
        Assert.True(all.Value.Items[0].CanCancel);
    }

    /// <summary>Another member cannot cancel a reservation that is not theirs even through the staff-capable handler (no shop.fulfil), unchanged from the member rules.</summary>
    [Fact]
    public async Task Plain_member_still_cannot_cancel_someone_elses_reservation()
    {
        var gym = await SeedGymAsync();
        var owner = await SeedMemberAsync(gym, points: 100);
        var other = await SeedMemberAsync(gym);
        var item = await SeedItemAsync(gym, stock: 5);
        var reserved = await ReserveAsync(gym, owner, item.Id, 1, PayWith.Counter);

        Assert.Equal("Shop.ReservationNotFound", (await CancelAsync(gym, other, reserved.Value!.Id)).Error.Code);
    }
    private async Task<int> RunExpiryAsync()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RunShopReservationExpiryCommand());
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private async Task MakeDueAsync(Guid reservationId)
    {
        await using var db = SeedDb();
        await db.ShopReservations.IgnoreQueryFilters().Where(r => r.Id == reservationId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.ReservedAt, DateTimeOffset.UtcNow.AddHours(-50)).SetProperty(r => r.ExpiresAt, DateTimeOffset.UtcNow.AddHours(-2)));
    }

    /// <summary>M6.7-B: a reservation past its valid time becomes Expired, its stock and points go back once, and running the job again changes nothing. This works across gyms, and a reservation still inside its time is left alone.</summary>
    [Fact]
    public async Task Expiry_job_returns_stock_and_points_once_across_gyms()
    {
        var gymA = await SeedGymAsync();
        var gymB = await SeedGymAsync();
        var a = await SeedMemberAsync(gymA, points: 500);
        var b = await SeedMemberAsync(gymB, points: 300);
        var itemA = await SeedItemAsync(gymA, stock: 5);
        var itemB = await SeedItemAsync(gymB, stock: 5);
        var late = await ReserveAsync(gymA, a, itemA.Id, 2, PayWith.Points);
        var counter = await ReserveAsync(gymB, b, itemB.Id, 1, PayWith.Counter);
        var fresh = await ReserveAsync(gymA, a, itemA.Id, 1, PayWith.Points);
        await MakeDueAsync(late.Value!.Id);
        await MakeDueAsync(counter.Value!.Id);

        var first = await RunExpiryAsync();
        var second = await RunExpiryAsync();

        Assert.Equal((2, 0), (first, second));
        var stateA = await StateAsync(gymA, itemA, a);
        Assert.Equal((4, 400), (stateA.Stock, stateA.Balance));
        Assert.Equal(5, (await StateAsync(gymB, itemB, b)).Stock);
        await using var db = SeedDb();
        var statuses = await db.ShopReservations.IgnoreQueryFilters().ToDictionaryAsync(r => r.Id, r => r.Status);
        Assert.Equal((ShopReservationStatus.Expired, ShopReservationStatus.Expired, ShopReservationStatus.Reserved),
            (statuses[late.Value.Id], statuses[counter.Value.Id], statuses[fresh.Value!.Id]));
        var refund = Assert.Single(await db.PointTransactions.IgnoreQueryFilters().Where(t => t.UserId == a.Id && t.Reason == PointReason.ShopRefund).ToListAsync());
        Assert.Equal((200, late.Value.Id), (refund.Points, refund.SourceId));
    }

    /// <summary>Collected and cancelled reservations are never expired or refunded again, even when their time has passed.</summary>
    [Fact]
    public async Task Expiry_job_ignores_collected_and_cancelled_reservations()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var staff = await SeedMemberAsync(gym, roleId: GymRoles.FrontDeskId);
        var item = await SeedItemAsync(gym, stock: 5);
        var collected = await ReserveAsync(gym, member, item.Id, 1, PayWith.Points);
        var cancelled = await ReserveAsync(gym, member, item.Id, 1, PayWith.Points);
        await using (var ctx = As(staff.Id, staff.Email!, workspaceId: gym))
            Assert.True((await ctx.Sender.Send(new FulfilShopReservationCommand(collected.Value!.Id))).IsSuccess);
        await CancelAsync(gym, member, cancelled.Value!.Id);
        await MakeDueAsync(collected.Value.Id);
        await MakeDueAsync(cancelled.Value.Id);
        var before = await StateAsync(gym, item, member);

        Assert.Equal(0, await RunExpiryAsync());

        Assert.Equal(before, await StateAsync(gym, item, member));
    }

    /// <summary>A member cancelling and the job running at the same moment return stock and points once between them.</summary>
    [Fact]
    public async Task Expiry_job_racing_a_member_cancel_returns_stock_and_points_once()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym, points: 500);
        var item = await SeedItemAsync(gym, stock: 5);
        var reserved = await ReserveAsync(gym, member, item.Id, 2, PayWith.Points);
        await MakeDueAsync(reserved.Value!.Id);

        await Task.WhenAll(CancelAsync(gym, member, reserved.Value.Id), RunExpiryAsync(), RunExpiryAsync());

        var state = await StateAsync(gym, item, member);
        Assert.Equal((5, 500), (state.Stock, state.Balance));
        await using var db = SeedDb();
        Assert.Equal(1, await db.PointTransactions.IgnoreQueryFilters().CountAsync(t => t.UserId == member.Id && t.Reason == PointReason.ShopRefund));
    }

    /// <summary>M6.2-B: with member cancel switched off the list says canCancel false (the button is hidden) while an open reservation of a product that allows it says true.</summary>
    [Fact]
    public async Task My_reservations_hide_cancel_when_the_product_switched_it_off()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym);
        var off = await SeedItemAsync(gym, stock: 5, memberMayCancel: false);
        var on = await SeedItemAsync(gym, stock: 5);
        await ReserveAsync(gym, member, off.Id, 1, PayWith.Counter);
        await ReserveAsync(gym, member, on.Id, 1, PayWith.Counter);

        var rows = (await ListMineAsync(gym, member, ReservationView.Active)).Value!.Items;

        Assert.Equal([true, false], rows.Select(r => r.CanCancel).ToArray());
    }
}
