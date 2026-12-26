using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Domain.Shop;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M6.0-B schema (ER v4.2, Module 6): shop categories, products and reservations on the real database: defaults,
/// the unique category name and reservation number, the checks and the gym filter.
/// </summary>
[Collection("Integration")]
public sealed class ShopSchemaTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private CoreDbContext Db(TenantScope scope)
        => new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);

    private TenantScope ScopeFor(Guid workspaceId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(workspaceId);
        return scope;
    }

    private async Task<(Workspace Gym, User Member)> SeedGymAndMemberAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"s-{Uid()}" };
        var member = new User { Id = Guid.NewGuid(), Email = $"s-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        seed.Users.Add(member);
        await seed.SaveChangesAsync();
        return (gym, member);
    }

    private static ShopCategory NewCategory(Guid gymId, string name = "Shakes") => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, Name = name,
    };

    private static ShopItem NewItem(Guid gymId, Guid categoryId) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, CategoryId = categoryId, Name = "Protein shake", Price = 4.5m,
    };

    private static ShopReservation NewReservation(Guid gymId, Guid userId, Guid itemId, int number) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, UserId = userId, ItemId = itemId, ReservationNumber = number,
        Quantity = 1, PayWith = ShopPayWith.Counter, ReservedAt = DateTimeOffset.UtcNow, ExpiresAt = DateTimeOffset.UtcNow.AddHours(48),
    };

    /// <summary>Seeds a gym with one category and one product and returns the product id.</summary>
    private async Task<Guid> SeedItemAsync(Guid gymId)
    {
        var category = NewCategory(gymId);
        var item = NewItem(gymId, category.Id);
        await using var db = Db(ScopeFor(gymId));
        db.ShopCategories.Add(category);
        db.ShopItems.Add(item);
        await db.SaveChangesAsync();
        return item.Id;
    }

    /// <summary>A new product allows 3 per reservation and 48 valid hours; a new reservation is Reserved with no points spent; the reservation counter starts at 1.</summary>
    [Fact]
    public async Task Defaults_are_applied()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var itemId = await SeedItemAsync(gym.Id);
        var reservation = NewReservation(gym.Id, member.Id, itemId, 1);
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.ShopReservations.Add(reservation);
            db.GymSettings.Add(new GymSettings { WorkspaceId = gym.Id, JoinCode = Uid()[..8], CheckInQrToken = Uid() });
            await db.SaveChangesAsync();
        }

        await using var read = Db(ScopeFor(gym.Id));
        var item = await read.ShopItems.SingleAsync(i => i.Id == itemId);
        Assert.Equal((3, 48, true, false, false), (item.MaxPerReservation, item.ReservationValidHours, item.IsActive, item.MemberMayCancel, item.TrackStock));
        Assert.Null(item.PointsPrice);
        var saved = await read.ShopReservations.SingleAsync(r => r.Id == reservation.Id);
        Assert.Equal(ShopReservationStatus.Reserved, saved.Status);
        Assert.Equal(0, saved.PointsSpent);
        Assert.Equal(1, (await read.GymSettings.SingleAsync()).NextReservationNumber);
    }

    /// <summary>Category names are unique within a gym; another gym may use the same name.</summary>
    [Fact]
    public async Task Category_name_is_unique_per_gym()
    {
        var (gymA, _) = await SeedGymAndMemberAsync();
        var (gymB, _) = await SeedGymAndMemberAsync();
        await using (var db = Db(ScopeFor(gymA.Id)))
        {
            db.ShopCategories.Add(NewCategory(gymA.Id));
            await db.SaveChangesAsync();
        }
        await using (var db = Db(ScopeFor(gymB.Id)))
        {
            db.ShopCategories.Add(NewCategory(gymB.Id));
            await db.SaveChangesAsync();
        }

        await using var duplicate = Db(ScopeFor(gymA.Id));
        duplicate.ShopCategories.Add(NewCategory(gymA.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync());
    }

    /// <summary>The reservation number is unique within a gym, and the same number may exist in another gym.</summary>
    [Fact]
    public async Task Reservation_number_is_unique_per_gym()
    {
        var (gymA, memberA) = await SeedGymAndMemberAsync();
        var (gymB, memberB) = await SeedGymAndMemberAsync();
        var itemA = await SeedItemAsync(gymA.Id);
        var itemB = await SeedItemAsync(gymB.Id);
        await using (var db = Db(ScopeFor(gymA.Id)))
        {
            db.ShopReservations.Add(NewReservation(gymA.Id, memberA.Id, itemA, 42));
            await db.SaveChangesAsync();
        }
        await using (var db = Db(ScopeFor(gymB.Id)))
        {
            db.ShopReservations.Add(NewReservation(gymB.Id, memberB.Id, itemB, 42));
            await db.SaveChangesAsync();
        }

        await using var duplicate = Db(ScopeFor(gymA.Id));
        duplicate.ShopReservations.Add(NewReservation(gymA.Id, memberA.Id, itemA, 42));
        await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync());
    }

    /// <summary>A reservation paid at the counter cannot carry points, and a quantity below 1 is refused.</summary>
    [Fact]
    public async Task Reservation_checks_are_enforced()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var itemId = await SeedItemAsync(gym.Id);

        var counterWithPoints = NewReservation(gym.Id, member.Id, itemId, 1);
        counterWithPoints.PointsSpent = 50;
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.ShopReservations.Add(counterWithPoints);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        var noQuantity = NewReservation(gym.Id, member.Id, itemId, 2);
        noQuantity.Quantity = 0;
        await using var db2 = Db(ScopeFor(gym.Id));
        db2.ShopReservations.Add(noQuantity);
        await Assert.ThrowsAsync<DbUpdateException>(() => db2.SaveChangesAsync());
    }

    /// <summary>A points reservation points to the ledger row that took the points, once, and only a real row.</summary>
    [Fact]
    public async Task Points_reservation_links_one_spend_row()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var itemId = await SeedItemAsync(gym.Id);
        var spend = new PointTransaction
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, Points = -50, Reason = PointReason.ShopSpend,
            IdempotencyKey = Guid.NewGuid().ToString(), OccurredAt = DateTimeOffset.UtcNow,
        };
        var first = NewReservation(gym.Id, member.Id, itemId, 1);
        first.PayWith = ShopPayWith.Points;
        first.PointsSpent = 50;
        first.SpendTransactionId = spend.Id;
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.PointTransactions.Add(spend);
            db.ShopReservations.Add(first);
            await db.SaveChangesAsync();
        }

        var second = NewReservation(gym.Id, member.Id, itemId, 2);
        second.PayWith = ShopPayWith.Points;
        second.PointsSpent = 50;
        second.SpendTransactionId = spend.Id;
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.ShopReservations.Add(second);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        var missing = NewReservation(gym.Id, member.Id, itemId, 3);
        missing.PayWith = ShopPayWith.Points;
        missing.PointsSpent = 50;
        missing.SpendTransactionId = Guid.NewGuid();
        await using var db3 = Db(ScopeFor(gym.Id));
        db3.ShopReservations.Add(missing);
        await Assert.ThrowsAsync<DbUpdateException>(() => db3.SaveChangesAsync());
    }

    /// <summary>A product needs a price of 0 or more, a positive points price, a stock of 0 or more and at least one unit per reservation.</summary>
    [Fact]
    public async Task Item_checks_are_enforced()
    {
        var (gym, _) = await SeedGymAndMemberAsync();
        var category = NewCategory(gym.Id);
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.ShopCategories.Add(category);
            await db.SaveChangesAsync();
        }

        foreach (var bad in new Action<ShopItem>[]
                 {
                     i => i.Price = -1m,
                     i => i.PointsPrice = 0,
                     i => i.MaxPerReservation = -1,
                     i => i.StockQuantity = -1,
                 })
        {
            var item = NewItem(gym.Id, category.Id);
            bad(item);
            await using var db = Db(ScopeFor(gym.Id));
            db.ShopItems.Add(item);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    /// <summary>The gym filter hides another gym's categories, products and reservations.</summary>
    [Fact]
    public async Task Another_gyms_shop_rows_are_hidden()
    {
        var (gymA, member) = await SeedGymAndMemberAsync();
        var (gymB, _) = await SeedGymAndMemberAsync();
        var itemId = await SeedItemAsync(gymA.Id);
        await using (var db = Db(ScopeFor(gymA.Id)))
        {
            db.ShopReservations.Add(NewReservation(gymA.Id, member.Id, itemId, 1));
            await db.SaveChangesAsync();
        }

        await using var other = Db(ScopeFor(gymB.Id));
        Assert.False(await other.ShopCategories.AnyAsync());
        Assert.False(await other.ShopItems.AnyAsync());
        Assert.False(await other.ShopReservations.AnyAsync());
    }
}
