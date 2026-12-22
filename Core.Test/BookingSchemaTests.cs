using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Domain.Bookings;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M3.0-B schema (ER v4.2, Module 3): spaces, services, sessions and bookings on the real database:
/// defaults, the one-open-booking rule, the unique space name, the time checks and the gym filter.
/// </summary>
[Collection("Integration")]
public sealed class BookingSchemaTests(PgContainerFixture pg) : IntegrationTestBase(pg)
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
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"b-{Uid()}" };
        var member = new User { Id = Guid.NewGuid(), Email = $"b-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        seed.Users.Add(member);
        await seed.SaveChangesAsync();
        return (gym, member);
    }

    private static Service NewService(Guid gymId) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, Name = "Yoga", Kind = ServiceKind.Class,
        DurationMinutes = 60, DefaultCapacity = 10,
    };

    private static Session NewSession(Guid gymId, Guid serviceId, DateTimeOffset startsAt) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, ServiceId = serviceId,
        StartsAt = startsAt, EndsAt = startsAt.AddHours(1), Capacity = 10,
    };

    private static Booking NewBooking(Guid gymId, Guid sessionId, Guid memberId, BookingStatus status = BookingStatus.Requested) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, SessionId = sessionId, MemberUserId = memberId, Status = status,
    };

    /// <summary>Seeds a gym with one service and one session, and returns the session id.</summary>
    private async Task<Guid> SeedSessionAsync(Guid gymId)
    {
        var service = NewService(gymId);
        var session = NewSession(gymId, service.Id, DateTimeOffset.UtcNow.AddDays(1));
        await using var db = Db(ScopeFor(gymId));
        db.Services.Add(service);
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return session.Id;
    }

    /// <summary>A new service needs approval, a new session is Scheduled, and a new booking is a member's Requested booking.</summary>
    [Fact]
    public async Task Defaults_are_applied()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var sessionId = await SeedSessionAsync(gym.Id);
        var bookingId = Guid.NewGuid();
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.Bookings.Add(new Booking { Id = bookingId, WorkspaceId = gym.Id, SessionId = sessionId, MemberUserId = member.Id });
            await db.SaveChangesAsync();
        }

        await using var read = Db(ScopeFor(gym.Id));
        var saved = await read.Bookings.SingleAsync(b => b.Id == bookingId);
        Assert.Equal(BookingStatus.Requested, saved.Status);
        Assert.Equal(BookingSource.Member, saved.Source);
        Assert.Null(saved.CheckInId);
        var session = await read.Sessions.SingleAsync(s => s.Id == sessionId);
        Assert.Equal(SessionStatus.Scheduled, session.Status);
        var service = await read.Services.SingleAsync(s => s.Id == session.ServiceId);
        Assert.True(service.RequiresApproval);
        Assert.True(service.IsActive);
    }

    /// <summary>A member cannot hold two open bookings (Requested, Approved or CancelRequested) for one session.</summary>
    [Fact]
    public async Task Second_open_booking_for_one_session_is_refused()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var sessionId = await SeedSessionAsync(gym.Id);
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.Bookings.Add(NewBooking(gym.Id, sessionId, member.Id, BookingStatus.Approved));
            await db.SaveChangesAsync();
        }

        await using var second = Db(ScopeFor(gym.Id));
        second.Bookings.Add(NewBooking(gym.Id, sessionId, member.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => second.SaveChangesAsync());
    }

    /// <summary>Withdrawn, rejected and cancelled bookings stay as history and do not stop a new request for the same session.</summary>
    [Fact]
    public async Task Member_may_book_again_after_a_closed_booking()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var sessionId = await SeedSessionAsync(gym.Id);
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.Bookings.Add(NewBooking(gym.Id, sessionId, member.Id, BookingStatus.Withdrawn));
            db.Bookings.Add(NewBooking(gym.Id, sessionId, member.Id, BookingStatus.Rejected));
            db.Bookings.Add(NewBooking(gym.Id, sessionId, member.Id, BookingStatus.Cancelled));
            db.Bookings.Add(NewBooking(gym.Id, sessionId, member.Id));
            await db.SaveChangesAsync();
        }

        await using var read = Db(ScopeFor(gym.Id));
        Assert.Equal(4, await read.Bookings.CountAsync(b => b.SessionId == sessionId));
    }

    /// <summary>Space names are unique within a gym; another gym may use the same name.</summary>
    [Fact]
    public async Task Space_name_is_unique_per_gym()
    {
        var (gymA, _) = await SeedGymAndMemberAsync();
        var (gymB, _) = await SeedGymAndMemberAsync();
        await using (var db = Db(ScopeFor(gymA.Id)))
        {
            db.Spaces.Add(new Space { Id = Guid.NewGuid(), WorkspaceId = gymA.Id, Name = "Studio" });
            await db.SaveChangesAsync();
        }
        await using (var db = Db(ScopeFor(gymB.Id)))
        {
            db.Spaces.Add(new Space { Id = Guid.NewGuid(), WorkspaceId = gymB.Id, Name = "Studio" });
            await db.SaveChangesAsync();
        }

        await using var duplicate = Db(ScopeFor(gymA.Id));
        duplicate.Spaces.Add(new Space { Id = Guid.NewGuid(), WorkspaceId = gymA.Id, Name = "Studio" });
        await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync());
    }

    /// <summary>A session that ends before it starts is refused by the database check.</summary>
    [Fact]
    public async Task Session_must_end_after_it_starts()
    {
        var (gym, _) = await SeedGymAndMemberAsync();
        var service = NewService(gym.Id);
        var session = NewSession(gym.Id, service.Id, DateTimeOffset.UtcNow.AddDays(1));
        session.EndsAt = session.StartsAt.AddMinutes(-30);

        await using var db = Db(ScopeFor(gym.Id));
        db.Services.Add(service);
        db.Sessions.Add(session);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    /// <summary>The gym filter hides another gym's sessions and bookings.</summary>
    [Fact]
    public async Task Another_gyms_sessions_and_bookings_are_hidden()
    {
        var (gymA, member) = await SeedGymAndMemberAsync();
        var (gymB, _) = await SeedGymAndMemberAsync();
        var sessionId = await SeedSessionAsync(gymA.Id);
        await using (var db = Db(ScopeFor(gymA.Id)))
        {
            db.Bookings.Add(NewBooking(gymA.Id, sessionId, member.Id));
            await db.SaveChangesAsync();
        }

        await using var other = Db(ScopeFor(gymB.Id));
        Assert.False(await other.Sessions.AnyAsync(s => s.Id == sessionId));
        Assert.False(await other.Bookings.AnyAsync(b => b.SessionId == sessionId));
    }
}
