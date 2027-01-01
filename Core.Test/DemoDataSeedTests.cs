using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;
using Core.Domain.Challenges;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Social;
using Core.Infrastructure.Identity;
using Core.Infrastructure.Persistence;
using Core.Infrastructure.Persistence.Demo;
using Core.Infrastructure.Persistence.Repositories;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The demo world (S0.15B). Each test works in its own fresh database (migrated, so roles and levels exist), so the shared
/// test database never gets demo users. The demo password is made at run time and written nowhere.
/// </summary>
[Collection("Integration")]
public sealed class DemoDataSeedTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static string NewPassword() => "Dm-" + Guid.NewGuid().ToString("N") + "!aA1";

    private sealed class FreshDb(string connectionString, Func<Task> drop) : IAsyncDisposable
    {
        public string ConnectionString { get; } = connectionString;

        public CoreDbContext Open(ITenantScope? scope = null)
            => new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(ConnectionString).Options, scope);

        public async ValueTask DisposeAsync() => await drop();
    }

    private async Task<FreshDb> FreshDbAsync()
    {
        var name = $"demo_{Uid()}";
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

    private static Task<DemoSeedResult> RunSeedAsync(FreshDb fresh, string password, ILogger? logger = null)
    {
        var scope = new TenantScope(Microsoft.Extensions.Logging.Abstractions.NullLogger<TenantScope>.Instance);
        var db = fresh.Open(scope);
        return RunAndDispose(db, scope, password, logger);
    }

    private static async Task<DemoSeedResult> RunAndDispose(CoreDbContext db, TenantScope scope, string password, ILogger? logger)
    {
        await using (db)
            return await DemoDataSeeder.RunAsync(db, scope, new PasswordHasher(), password,
                new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero),
                logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
    }

    /// <summary>Three Managed gyms, each with time zone, settings, the nine point rules, the right approval switch and a fixed join code.</summary>
    [Fact]
    public async Task Three_managed_gyms_start_with_their_defaults()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());

        await using var db = fresh.Open();
        var gyms = await db.Workspaces.Where(w => w.Kind == WorkspaceKind.Managed).OrderBy(w => w.Name).ToListAsync();
        Assert.Equal(3, gyms.Count);
        Assert.All(gyms, g => Assert.Equal("Asia/Beirut", g.TimeZone));

        foreach (var demo in DemoIds.Gyms)
        {
            var id = DemoIds.GymId(demo);
            var settings = await db.GymSettings.IgnoreQueryFilters().SingleAsync(s => s.WorkspaceId == id);
            Assert.Equal(demo.JoinCode, settings.JoinCode);
            Assert.Equal(demo.RequiresApproval, settings.JoinRequiresApproval);
            Assert.NotEmpty(settings.CheckInQrToken);
            Assert.Equal(GymSettings.DefaultBookingCancelWindowHours, settings.BookingCancelWindowHours);
            Assert.Equal(GymSettings.DefaultDailyPointCap, settings.DailyPointCap);
            Assert.Equal(1, settings.NextReservationNumber);
            Assert.Equal(9, await db.PointRules.IgnoreQueryFilters().CountAsync(r => r.WorkspaceId == id));
        }

        // Both ways to show: two gyms ask staff to approve, one lets people in at once.
        Assert.Equal([true, true, false], DemoIds.Gyms.Select(g => g.RequiresApproval));
    }

    /// <summary>Four staff per gym with the four staff roles; 30, 15 and 10 active members; 3 people waiting, not active.</summary>
    [Fact]
    public async Task Staff_members_and_pending_requests_are_seeded_per_gym()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());

        await using var db = fresh.Open();
        var rows = await db.WorkspaceMemberships.AsNoTracking().Where(m => DemoIds.Gyms.Select(DemoIds.GymId).Contains(m.WorkspaceId)).ToListAsync();

        foreach (var demo in DemoIds.Gyms)
        {
            var mine = rows.Where(m => m.WorkspaceId == DemoIds.GymId(demo)).ToList();
            Assert.Equal(
                [Guid.Parse("00000000-0000-0000-0000-000000000001"), GymRoles.ManagerId, GymRoles.CoachId, GymRoles.FrontDeskId],
                mine.Where(m => m.RoleId != GymRoles.MemberId).OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
                    .Select(m => m.RoleId).OrderBy(r => r == GymRoles.ManagerId ? 1 : r == GymRoles.CoachId ? 2 : r == GymRoles.FrontDeskId ? 3 : 0));
            Assert.Equal(demo.MemberCount, mine.Count(m => m.RoleId == GymRoles.MemberId && m.Status == MembershipStatus.Active));
            Assert.Equal(demo.PendingCount, mine.Count(m => m.Status == MembershipStatus.Pending));
        }

        var pending = rows.Where(m => m.Status == MembershipStatus.Pending).ToList();
        Assert.Equal(3, pending.Count);
        Assert.All(pending, m =>
        {
            Assert.False(m.IsActive);
            Assert.Null(m.ApprovedAt);
            Assert.Null(m.ApprovedByUserId);
        });
        Assert.All(rows.Where(m => m.Status == MembershipStatus.Active), m => Assert.True(m.IsActive));
    }

    /// <summary>One person is in two gyms; two Iron Forge members were referred by the same member; every profile has its membership's gym and a unique number.</summary>
    [Fact]
    public async Task Two_gym_member_referrals_and_profiles_are_linked()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());

        await using var db = fresh.Open();
        var twoGym = await db.Users.SingleAsync(u => u.Email == DemoIds.TwoGymMemberEmail);
        var gymsOfTwoGym = await db.WorkspaceMemberships.Where(m => m.UserId == twoGym.Id).Select(m => m.WorkspaceId).ToListAsync();
        Assert.Equal(2, gymsOfTwoGym.Count);

        var forge = DemoIds.GymId(DemoIds.Gyms[0]);
        var referrer = await db.Users.SingleAsync(u => u.Email == DemoIds.MemberEmail(DemoIds.Gyms[0], DemoIds.ReferrerMemberNumber));
        var referred = await db.WorkspaceMemberships.Where(m => m.ReferredByUserId == referrer.Id).ToListAsync();
        Assert.Equal(2, referred.Count);
        Assert.All(referred, m => Assert.Equal(forge, m.WorkspaceId));
        var days = referred.Select(m => (DateTimeOffset.Parse("2026-12-28T00:00:00Z") - m.JoinedAt).Days).OrderBy(d => d).ToList();
        Assert.Equal([4, 60], days); // one still waiting for a first check-in, one past the 30-day window

        var profiles = await db.MemberProfiles.IgnoreQueryFilters().ToListAsync();
        var memberships = await db.WorkspaceMemberships.ToDictionaryAsync(m => m.Id);
        Assert.All(profiles, p => Assert.Equal(memberships[p.WorkspaceMembershipId].WorkspaceId, p.WorkspaceId));
        var numbered = profiles.Where(p => p.MemberNumber is not null).ToList(); // people waiting for approval have no number yet
        Assert.Equal(numbered.Count, numbered.Select(p => (p.WorkspaceId, p.MemberNumber)).Distinct().Count());
        Assert.Equal(55, numbered.Count);
    }

    /// <summary>A second run adds nothing and changes nothing: no duplicates of any kind.</summary>
    [Fact]
    public async Task Running_the_seed_twice_creates_no_duplicates()
    {
        await using var fresh = await FreshDbAsync();
        var password = NewPassword();

        var first = await RunSeedAsync(fresh, password);
        var snapshot = await CountsAsync(fresh);
        var second = await RunSeedAsync(fresh, password);

        Assert.True(first.Created > 100);
        Assert.Equal(0, first.AlreadyThere);
        Assert.Equal(0, second.Created);
        Assert.Equal(first.Created, second.AlreadyThere);
        Assert.Equal(snapshot, await CountsAsync(fresh));
    }

    /// <summary>Half-finished data is completed, not doubled: a deleted membership comes back and nothing else changes.</summary>
    [Fact]
    public async Task A_missing_row_is_added_back_without_touching_the_rest()
    {
        await using var fresh = await FreshDbAsync();
        var password = NewPassword();
        await RunSeedAsync(fresh, password);
        var before = await CountsAsync(fresh);

        await using (var db = fresh.Open())
            await db.Database.ExecuteSqlRawAsync("DELETE FROM \"MemberProfiles\" WHERE \"WorkspaceId\" = {0} AND \"MemberNumber\" = 'F0010'", DemoIds.GymId(DemoIds.Gyms[0]));

        var again = await RunSeedAsync(fresh, password);

        Assert.Equal(1, again.Created);
        Assert.Equal(before, await CountsAsync(fresh));
    }

    /// <summary>The same people, in the same order, every time (fixed random seed).</summary>
    [Fact]
    public async Task Two_fresh_databases_get_the_same_people()
    {
        await using var a = await FreshDbAsync();
        await using var b = await FreshDbAsync();
        await RunSeedAsync(a, NewPassword());
        await RunSeedAsync(b, NewPassword());

        async Task<List<string>> People(FreshDb f)
        {
            await using var db = f.Open();
            return await db.Users.Where(u => u.Email!.EndsWith("@demo.gymapp.test")).OrderBy(u => u.Email)
                .Select(u => u.Email + "|" + u.FirstName + "|" + u.LastName + "|" + u.DateOfBirth + "|" + u.Gender).ToListAsync();
        }

        var first = await People(a);
        Assert.Equal(first, await People(b));
        Assert.Equal(12 + 30 + 15 + 10 - 1 + 3, first.Count);
    }

    /// <summary>Demo people hold no real address and no unknown password hash is written twice differently: all share the run's hash, which is never the plain text.</summary>
    [Fact]
    public async Task Demo_users_use_the_reserved_domain_and_never_store_the_password()
    {
        await using var fresh = await FreshDbAsync();
        var password = NewPassword();
        await RunSeedAsync(fresh, password);

        await using var db = fresh.Open();
        var users = await db.Users.Where(u => u.Email!.EndsWith("@demo.gymapp.test")).ToListAsync();
        Assert.NotEmpty(users);
        Assert.All(users, u =>
        {
            Assert.DoesNotContain(password, u.PasswordHash);
            Assert.True(u.EmailVerified);
            Assert.False(u.IsPlatformAdmin);
        });
        Assert.Equal(1, users.Select(u => u.PasswordHash).Distinct().Count());
    }

    /// <summary>
    /// A member who left and joined again has another membership row with a new id (leaving deletes the old row, or marks it
    /// Left and keeps it). A restart (the seed runs again) must not add the planned row beside it: that would be a second open
    /// membership, break the unique index and stop the API starting. A member who left and did not come back by a kept
    /// Left row stays gone; one whose row was deleted comes back, because nothing remembers them.
    /// </summary>
    [Fact]
    public async Task Running_again_after_a_member_left_and_rejoined_adds_nothing_and_does_not_crash()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        var forge = DemoIds.Gyms[0];
        var gymId = DemoIds.GymId(forge);
        Guid Member(int n) => DemoIds.For($"user:{DemoIds.MemberEmail(forge, n)}");
        var deletedThenRejoined = Member(10);
        var keptThenRejoined = Member(11);
        var keptLeft = Member(12);
        var deletedNotBack = Member(13);

        await using (var db = fresh.Open(new TenantScope(Microsoft.Extensions.Logging.Abstractions.NullLogger<TenantScope>.Instance)))
        {
            WorkspaceMembership Rows(Guid user) => db.WorkspaceMemberships.IgnoreQueryFilters().Single(m => m.UserId == user && m.WorkspaceId == gymId);
            void Rejoin(Guid user) => db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = user, WorkspaceId = gymId, RoleId = GymRoles.MemberId,
                Status = MembershipStatus.Active, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });

            db.WorkspaceMemberships.Remove(Rows(deletedThenRejoined));
            await db.SaveChangesAsync();
            Rejoin(deletedThenRejoined);
            foreach (var user in new[] { keptThenRejoined, keptLeft })
            {
                var row = Rows(user);
                row.Status = MembershipStatus.Left;
                row.IsActive = false;
            }
            await db.SaveChangesAsync();
            Rejoin(keptThenRejoined);
            db.WorkspaceMemberships.Remove(Rows(deletedNotBack));
            await db.SaveChangesAsync();
        }

        var again = await RunSeedAsync(fresh, NewPassword());

        Assert.Equal(2, again.Created); // only the member whose row was deleted: membership and profile
        await using var check = fresh.Open();
        async Task<int> Active(Guid user) => await check.WorkspaceMemberships.IgnoreQueryFilters()
            .CountAsync(m => m.UserId == user && m.WorkspaceId == gymId && m.Status == MembershipStatus.Active);
        Assert.Equal(1, await Active(deletedThenRejoined));
        Assert.Equal(1, await Active(keptThenRejoined));
        Assert.Equal(0, await Active(keptLeft));
        Assert.Equal(1, await Active(deletedNotBack));
    }

    /// <summary>The gates: off means nothing, and Production, EF tooling, a missing and a weak password each refuse without naming the password.</summary>
    [Fact]
    public void Gates_refuse_production_tooling_and_a_missing_or_weak_password()
    {
        static IConfiguration Config(params (string Key, string? Value)[] pairs)
            => new ConfigurationBuilder().AddInMemoryCollection(pairs.Select(p => new KeyValuePair<string, string?>(p.Key, p.Value))).Build();

        var good = NewPassword();
        Assert.Null(DemoDataStartup.WhyNotRun(Config(), false, false));
        Assert.Null(DemoDataStartup.WhyNotRun(Config(("Seed:DemoData", "false"), ("Seed:DemoPassword", good)), false, false));
        Assert.Null(DemoDataStartup.WhyNotRun(Config(("Seed:DemoData", "TRUE"), ("Seed:DemoPassword", good)), false, false));
        Assert.Equal(string.Empty, DemoDataStartup.WhyNotRun(Config(("Seed:DemoData", "true"), ("Seed:DemoPassword", good)), false, false));

        var reasons = new[]
        {
            DemoDataStartup.WhyNotRun(Config(("Seed:DemoData", "true"), ("Seed:DemoPassword", good)), isProduction: true, isDesignTime: false),
            DemoDataStartup.WhyNotRun(Config(("Seed:DemoData", "true"), ("Seed:DemoPassword", good)), isProduction: false, isDesignTime: true),
            DemoDataStartup.WhyNotRun(Config(("Seed:DemoData", "true")), false, false),
            DemoDataStartup.WhyNotRun(Config(("Seed:DemoData", "true"), ("Seed:DemoPassword", "short1!")), false, false),
        };
        Assert.All(reasons, r =>
        {
            Assert.False(string.IsNullOrEmpty(r));
            Assert.DoesNotContain(good, r);
            Assert.DoesNotContain("short1!", r);
        });
    }

    /// <summary>With the flag on but no usable password, startup creates nothing and the warning does not contain the password.</summary>
    [Fact]
    public async Task Startup_without_a_usable_password_creates_nothing_and_logs_no_password()
    {
        await using var fresh = await FreshDbAsync();
        var log = new CapturingLogger();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Seed:DemoData"] = "true", ["Seed:DemoPassword"] = "weakpass",
        }).Build();

        var ran = await DemoDataStartup.RunIfEnabledAsync(new ServiceCollection().BuildServiceProvider(), config, isProduction: false, log);

        Assert.False(ran);
        Assert.Contains(log.Messages, m => m.Contains("Seed:DemoPassword"));
        Assert.DoesNotContain(log.Messages, m => m.Contains("weakpass"));
        await using var db = fresh.Open();
        Assert.Equal(0, await db.Users.CountAsync(u => u.Email!.EndsWith("@demo.gymapp.test")));
    }

    /// <summary>
    /// The real API with the flag on creates the demo world at startup and every demo role signs in with the password given
    /// to it, which reaches the process only through its environment.
    /// </summary>
    [Fact]
    public async Task The_api_seeds_at_startup_and_each_demo_role_can_sign_in()
    {
        await using var fresh = await FreshDbAsync();
        var password = NewPassword();

        await using var api = await ApiHost.StartAsync(fresh.ConnectionString,
            ("ASPNETCORE_ENVIRONMENT", "Staging"), ("Seed__DemoData", "true"), ("Seed__DemoPassword", password));

        var forge = DemoIds.Gyms[0];
        var accounts = new[]
        {
            DemoIds.StaffEmail(forge, "admin"), DemoIds.StaffEmail(forge, "manager"), DemoIds.StaffEmail(forge, "coach"),
            DemoIds.StaffEmail(forge, "frontdesk"), DemoIds.DemoMemberEmail, DemoIds.TwoGymMemberEmail,
        };
        foreach (var email in accounts)
        {
            var response = await api.Client.PostAsync("/api/v1/auth/login",
                new StringContent(JsonSerializer.Serialize(new { identifier = email, password }), Encoding.UTF8, "application/json"));
            var text = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{email}: {(int)response.StatusCode}");
            using var body = JsonDocument.Parse(text);
            Assert.False(string.IsNullOrEmpty(body.RootElement.GetProperty("payload").GetProperty("accessToken").GetString()));
        }

        // A person waiting for approval has an account but no gym access yet.
        var pendingLogin = await api.Client.PostAsync("/api/v1/auth/login",
            new StringContent(JsonSerializer.Serialize(new { identifier = DemoIds.PendingEmail(forge, 1), password }), Encoding.UTF8, "application/json"));
        // Signing in works (the account exists); the person just has no active gym yet, so there is no gym session.
        var pendingText = await pendingLogin.Content.ReadAsStringAsync();
        Assert.True(pendingLogin.StatusCode == HttpStatusCode.Forbidden, $"{(int)pendingLogin.StatusCode} {pendingText}");
        Assert.Contains("Auth.", pendingText);

        await using var db = fresh.Open();
        var users = await db.Users.CountAsync(u => u.Email!.EndsWith("@demo.gymapp.test"));
        Assert.Equal(69, users);
    }

    private static readonly DateTimeOffset Monday = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero); // 12:00 in Beirut

    private static async Task<DemoSeedResult> RunBookingSeedAsync(FreshDb fresh, DateTimeOffset now)
    {
        var scope = new TenantScope(Microsoft.Extensions.Logging.Abstractions.NullLogger<TenantScope>.Instance);
        await using var db = fresh.Open(scope);
        return await DemoBookingSeeder.RunAsync(db, scope, now, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
    }

    private static async Task<(List<Session> Sessions, List<Booking> Bookings)> BookingDataAsync(FreshDb fresh)
    {
        await using var db = fresh.Open();
        return (await db.Sessions.IgnoreQueryFilters().AsNoTracking().OrderBy(s => s.StartsAt).ToListAsync(),
            await db.Bookings.IgnoreQueryFilters().AsNoTracking().ToListAsync());
    }

    /// <summary>Iron Forge gets a space, a class, a personal service, coach hours, 14 days of sessions and some bookings.</summary>
    [Fact]
    public async Task Booking_seed_fills_iron_forge_and_leaves_places_free()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        await RunBookingSeedAsync(fresh, Monday);

        await using var db = fresh.Open();
        var forge = DemoIds.GymId(DemoIds.Gyms[0]);
        var services = await db.Services.IgnoreQueryFilters().ToListAsync();
        Assert.Equal([ServiceKind.Class, ServiceKind.Personal], services.Select(s => s.Kind).OrderBy(k => k));
        Assert.All(services, s => Assert.Equal(forge, s.WorkspaceId));
        Assert.Equal(forge, (await db.Spaces.IgnoreQueryFilters().SingleAsync()).WorkspaceId);
        Assert.Equal(7, await db.CoachAvailability.IgnoreQueryFilters().CountAsync());

        var (sessions, bookings) = await BookingDataAsync(fresh);
        Assert.Equal(14 * 3 - 1, sessions.Count); // today's 10:00 has passed
        Assert.All(sessions, s => Assert.True(s.StartsAt > Monday));
        // One coach and one room: no two sessions overlap.
        Assert.All(sessions.Zip(sessions.Skip(1)), pair => Assert.True(pair.First.EndsAt <= pair.Second.StartsAt));

        Assert.Contains(bookings, b => b.Status == BookingStatus.Approved);
        Assert.Contains(bookings, b => b.Status == BookingStatus.Requested);
        var demoMember = DemoIds.For($"user:{DemoIds.DemoMemberEmail}");
        Assert.DoesNotContain(bookings, b => b.MemberUserId == demoMember);
        Assert.All(sessions, s => Assert.True(
            bookings.Count(b => b.SessionId == s.Id && b.Status == BookingStatus.Approved) <= s.Capacity));
    }

    /// <summary>A second run adds nothing; a run two days later adds only the two new days and keeps what staff changed.</summary>
    [Fact]
    public async Task Booking_seed_runs_again_and_on_a_later_day_without_duplicates()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        var first = await RunBookingSeedAsync(fresh, Monday);
        var (sessions, bookings) = await BookingDataAsync(fresh);

        var second = await RunBookingSeedAsync(fresh, Monday);

        Assert.True(first.Created > 40);
        Assert.Equal(0, second.Created);

        // Staff cancel one session and change the coach's hours before the next start.
        var cancelled = sessions.Last().Id;
        await using (var db = fresh.Open())
        {
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == cancelled)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SessionStatus.Cancelled));
            await db.CoachAvailability.IgnoreQueryFilters().Where(a => a.DayOfWeek == DayOfWeek.Sunday).ExecuteDeleteAsync();
        }

        await RunBookingSeedAsync(fresh, Monday.AddDays(2));

        var (later, laterBookings) = await BookingDataAsync(fresh);
        var added = later.Where(s => sessions.All(o => o.Id != s.Id)).ToList();
        Assert.Equal(6, added.Count); // the two new days after the 14-day window, three each
        Assert.All(added, s => Assert.True(s.StartsAt > sessions.Last().StartsAt));
        Assert.All(laterBookings.Where(b => bookings.All(o => o.Id != b.Id)), b => Assert.Contains(added, s => s.Id == b.SessionId));
        Assert.Equal(SessionStatus.Cancelled, later.Single(s => s.Id == cancelled).Status);
        await using var check = fresh.Open();
        Assert.Equal(6, await check.CoachAvailability.IgnoreQueryFilters().CountAsync());
    }

    /// <summary>
    /// Staff move a seeded session to an earlier day. A start after that day has passed, while the original date is still
    /// ahead, does not add the same id again.
    /// </summary>
    [Fact]
    public async Task Booking_seed_leaves_a_session_moved_to_a_day_that_has_passed()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        await RunBookingSeedAsync(fresh, Monday);
        var (sessions, _) = await BookingDataAsync(fresh);
        var moved = sessions.First(s => s.StartsAt > Monday.AddDays(5));
        var startsAt = Monday.AddDays(1).AddHours(-5); // Tuesday morning
        await using (var db = fresh.Open())
        {
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == moved.Id).ExecuteUpdateAsync(s => s
                .SetProperty(x => x.StartsAt, startsAt)
                .SetProperty(x => x.EndsAt, startsAt.AddHours(1)));
        }

        await RunBookingSeedAsync(fresh, Monday.AddDays(2));

        var (later, _) = await BookingDataAsync(fresh);
        Assert.Equal(startsAt, later.Single(s => s.Id == moved.Id).StartsAt);
    }

    /// <summary>Coach hours staff cleared stay cleared, and no session is added for a coach without hours.</summary>
    [Fact]
    public async Task Booking_seed_does_not_put_back_hours_staff_cleared()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        await RunBookingSeedAsync(fresh, Monday);
        var (sessions, _) = await BookingDataAsync(fresh);
        await using (var db = fresh.Open())
            await db.CoachAvailability.IgnoreQueryFilters().ExecuteDeleteAsync();

        var again = await RunBookingSeedAsync(fresh, Monday.AddDays(2));

        Assert.Equal(0, again.Created);
        Assert.Equal(sessions.Count, (await BookingDataAsync(fresh)).Sessions.Count);
        await using var check = fresh.Open();
        Assert.Equal(0, await check.CoachAvailability.IgnoreQueryFilters().CountAsync());
    }

    /// <summary>A session staff already made for the coach is not doubled by a demo session at the same time.</summary>
    [Fact]
    public async Task Booking_seed_skips_a_time_the_coach_already_has()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        await RunBookingSeedAsync(fresh, Monday);
        var (sessions, _) = await BookingDataAsync(fresh);
        var taken = sessions[0];

        // The same hour, held by a session with another id (as if staff had made it first).
        await using (var db = fresh.Open())
        {
            await db.Bookings.IgnoreQueryFilters().Where(b => b.SessionId == taken.Id).ExecuteDeleteAsync();
            await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == taken.Id).ExecuteDeleteAsync();
            db.Sessions.Add(new Session
            {
                Id = Guid.NewGuid(), WorkspaceId = taken.WorkspaceId, ServiceId = taken.ServiceId, CoachUserId = taken.CoachUserId,
                StartsAt = taken.StartsAt.AddMinutes(30), EndsAt = taken.EndsAt.AddMinutes(30), Capacity = 1,
            });
            await db.SaveChangesAsync();
        }

        var again = await RunBookingSeedAsync(fresh, Monday);

        Assert.Equal(0, again.Created);
        Assert.DoesNotContain((await BookingDataAsync(fresh)).Sessions, s => s.Id == taken.Id);
    }

    /// <summary>After startup the demo member can book a free place through the real API.</summary>
    [Fact]
    public async Task The_demo_member_can_book_a_seeded_session()
    {
        await using var fresh = await FreshDbAsync();
        var password = NewPassword();
        await using var api = await ApiHost.StartAsync(fresh.ConnectionString,
            ("ASPNETCORE_ENVIRONMENT", "Staging"), ("Seed__DemoData", "true"), ("Seed__DemoPassword", password));

        var login = await api.Client.PostAsync("/api/v1/auth/login",
            new StringContent(JsonSerializer.Serialize(new { identifier = DemoIds.DemoMemberEmail, password }), Encoding.UTF8, "application/json"));
        using var loginBody = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = loginBody.RootElement.GetProperty("payload").GetProperty("accessToken").GetString();

        var (sessions, _) = await BookingDataAsync(fresh);
        var session = sessions.First(s => s.Capacity > 1 && s.StartsAt > DateTimeOffset.UtcNow.AddMinutes(5));
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/bookings")
        {
            Content = new StringContent(JsonSerializer.Serialize(new { sessionId = session.Id }), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await api.Client.SendAsync(request);

        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {text}");
        Assert.Contains("Approved", text);
    }

    private static async Task<DemoSeedResult> RunSeedBAsync(FreshDb fresh, DateTimeOffset now)
    {
        var scope = new TenantScope(Microsoft.Extensions.Logging.Abstractions.NullLogger<TenantScope>.Instance);
        await using var db = fresh.Open(scope);
        return await DemoSeedBSeeder.RunAsync(db, scope, now, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
    }

    /// <summary>Seed B (services side) fills every booking status twice, the General channel, reports, assistant chats and Comeback.</summary>
    [Fact]
    public async Task Seed_b_services_side_covers_every_state_and_runs_again_without_duplicates()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        await RunBookingSeedAsync(fresh, Monday);
        var first = await RunSeedBAsync(fresh, Monday);
        Assert.True(first.Created > 150);

        await using (var db = fresh.Open())
        {
            var bookings = await db.Bookings.IgnoreQueryFilters().AsNoTracking().ToListAsync();
            foreach (var status in Enum.GetValues<BookingStatus>())
                Assert.True(bookings.Count(b => b.Status == status) >= 2, $"booking status {status} needs two rows");

            Assert.Equal(100, await db.Messages.IgnoreQueryFilters().CountAsync());
            Assert.Equal(1, await db.Conversations.IgnoreQueryFilters().CountAsync(c => c.Type == Core.Domain.Chat.ConversationType.GymChannel));

            var cases = await db.ReportCases.IgnoreQueryFilters().AsNoTracking().ToListAsync();
            Assert.Equal(6, cases.Count);
            Assert.Equal(4, cases.Select(c => c.Status).Distinct().Count());

            Assert.Equal(2, await db.AssistantConversations.IgnoreQueryFilters()
                .CountAsync(c => c.Status == Core.Domain.Ai.AssistantThreadStatus.Closed));
            var escalations = await db.EscalationRequests.IgnoreQueryFilters().Select(e => e.Status).ToListAsync();
            Assert.Equal(Enum.GetValues<Core.Domain.Ai.EscalationState>().Order(), escalations.Order());

            var campaign = await db.ComebackCases.IgnoreQueryFilters().AsNoTracking().ToListAsync();
            Assert.Equal(10, campaign.Count);
            var held = campaign.Where(c => c.StudyGroup == Core.Domain.Comeback.ComebackStudyGroup.Holdout).ToList();
            Assert.Equal(2, held.Count);
            Assert.All(held, c => Assert.Null(c.NotificationId));
            Assert.All(campaign.Where(c => c.StudyGroup == Core.Domain.Comeback.ComebackStudyGroup.Treatment), c => Assert.NotNull(c.NotificationId));
            Assert.All(campaign.Where(c => c.Status == Core.Domain.Comeback.ComebackCaseStatus.Returned), c => Assert.NotNull(c.ReturnCheckInId));
        }

        var second = await RunSeedBAsync(fresh, Monday);
        Assert.Equal(0, second.Created);
    }

    /// <summary>Seed B run on later days adds nothing: the Comeback check-ins do not grow with the date.</summary>
    [Fact]
    public async Task Seed_b_comeback_adds_no_check_ins_when_started_on_a_later_day()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        await RunBookingSeedAsync(fresh, Monday);
        await RunSeedBAsync(fresh, Monday);

        await using (var db = fresh.Open())
            Assert.True(await db.CheckIns.IgnoreQueryFilters().CountAsync() > 0);
        int Count(CoreDbContext db) => db.CheckIns.IgnoreQueryFilters().Count();
        int before;
        await using (var db = fresh.Open())
            before = Count(db);

        foreach (var days in new[] { 1, 2, 7 })
        {
            await RunSeedBAsync(fresh, Monday.AddDays(days));
            await using var db = fresh.Open();
            Assert.Equal(before, Count(db));
            Assert.Equal(10, await db.ComebackCases.IgnoreQueryFilters().CountAsync());
        }
    }

    private sealed class FakeStorage(bool available = true, bool fails = false) : IMediaStorage
    {
        public Dictionary<string, (byte[] Content, string Type)> Objects { get; } = [];
        public int Uploads { get; private set; }
        public bool IsAvailable => available;

        public Task UploadAsync(string objectKey, byte[] content, string contentType, CancellationToken cancellationToken = default)
        {
            if (fails)
                throw new HttpRequestException("storage is down");
            Uploads++;
            Objects[objectKey] = (content, contentType);
            return Task.CompletedTask;
        }

        public Task<PresignedUpload> CreatePresignedPutAsync(string objectKey, string contentType, TimeSpan lifetime, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<StoredObjectInfo?> HeadAsync(string objectKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Func<string, string>?> GetPublicUrlBuilderAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<byte[]?> DownloadAsync(string objectKey, long maxBytes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DownloadToFileAsync(string objectKey, string filePath, long maxBytes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task UploadFileAsync(string objectKey, string filePath, string contentType, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private static async Task<DemoSeedResult> RunSocialSeedAsync(FreshDb fresh, IMediaStorage storage, DateTimeOffset now, ILogger? logger = null)
    {
        var scope = new TenantScope(Microsoft.Extensions.Logging.Abstractions.NullLogger<TenantScope>.Instance);
        await using var db = fresh.Open(scope);
        return await DemoSocialSeeder.RunAsync(db, scope, storage, now, logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
    }

    /// <summary>30 posts, 8 reels and 6 live stories in the three gyms, each with a ready, uploaded asset of its own gym; a second run adds and uploads nothing.</summary>
    [Fact]
    public async Task Social_seed_fills_the_feed_with_ready_media_and_runs_again_without_duplicates()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        var storage = new FakeStorage();

        var first = await RunSocialSeedAsync(fresh, storage, Monday);

        Assert.Equal(44, first.Created);
        await using var db = fresh.Open();
        var posts = await db.Posts.IgnoreQueryFilters().AsNoTracking().ToListAsync();
        var assets = await db.MediaAssets.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(a => a.Id);
        Assert.Equal(30, posts.Count(p => p.Type == PostType.Post));
        Assert.Equal(8, posts.Count(p => p.Type == PostType.Reel));
        Assert.Equal(6, posts.Count(p => p.Type == PostType.Story && p.ExpiresAt == Monday.AddHours(24)));
        Assert.Equal(3, posts.Select(p => p.WorkspaceId).Distinct().Count());
        Assert.Contains(posts, p => p.Caption!.Any(c => c is >= '\u0600' and <= '\u06FF'));
        Assert.All(posts, p =>
        {
            var asset = assets[p.MediaAssetId!.Value];
            Assert.Equal((PostStatus.Published, MediaStatus.Ready, p.WorkspaceId), (p.Status, asset.Status, asset.WorkspaceId));
            Assert.Equal(p.Type == PostType.Reel ? MediaKind.Video : MediaKind.Image, asset.Kind);
            Assert.Equal((asset.SizeBytes, asset.MimeType), (storage.Objects[asset.ObjectKey].Content.Length, storage.Objects[asset.ObjectKey].Type));
            Assert.True(storage.Objects.ContainsKey(asset.ThumbnailKey!));
        });

        var uploads = storage.Uploads;
        var second = await RunSocialSeedAsync(fresh, storage, Monday);

        Assert.Equal((0, 44), (second.Created, second.AlreadyThere));
        Assert.Equal(uploads, storage.Uploads);
        Assert.Equal(44, await db.Posts.IgnoreQueryFilters().CountAsync());
    }

    /// <summary>A later run gives demo stories another 24 hours, brings an expired one back and leaves deleted stories and other people's stories alone.</summary>
    [Fact]
    public async Task Social_seed_renews_only_demo_stories()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        await RunSocialSeedAsync(fresh, new FakeStorage(), Monday);
        Guid Story(int i) => DemoIds.For($"post:social:forge:Story:{i}");
        var (expired, deleted, own) = (Story(0), Story(1), Guid.NewGuid());
        await using (var db = fresh.Open(new TenantScope(Microsoft.Extensions.Logging.Abstractions.NullLogger<TenantScope>.Instance)))
        {
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == expired)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, PostStatus.Expired));
            await db.Posts.IgnoreQueryFilters().Where(p => p.Id == deleted)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, PostStatus.Deleted));
            db.Posts.Add(new Post
            {
                Id = own, WorkspaceId = DemoIds.GymId(DemoIds.Gyms[0]), AuthorUserId = DemoIds.For($"user:{DemoIds.DemoMemberEmail}"),
                Type = PostType.Story, Status = PostStatus.Published, ExpiresAt = Monday.AddHours(24),
            });
            await db.SaveChangesAsync();
        }

        await RunSocialSeedAsync(fresh, new FakeStorage(), Monday.AddDays(3));

        await using var check = fresh.Open();
        var stories = await check.Posts.IgnoreQueryFilters().Where(p => p.Type == PostType.Story).ToDictionaryAsync(p => p.Id);
        Assert.Equal((PostStatus.Published, Monday.AddDays(4)), (stories[Story(0)].Status, stories[Story(0)].ExpiresAt!.Value));
        Assert.Equal((PostStatus.Deleted, Monday.AddHours(24)), (stories[Story(1)].Status, stories[Story(1)].ExpiresAt!.Value));
        Assert.Equal(Monday.AddHours(24), stories[own].ExpiresAt);
        Assert.Equal(7, stories.Count);
    }

    /// <summary>Without media storage, or when an upload fails, no social row is written and the log says why.</summary>
    [Theory]
    [InlineData(false, false, "not configured")]
    [InlineData(true, true, "upload failed")]
    public async Task Social_seed_writes_nothing_without_working_storage(bool available, bool fails, string reason)
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        var log = new CapturingLogger();

        var result = await RunSocialSeedAsync(fresh, new FakeStorage(available, fails), Monday, log);

        Assert.Equal(0, result.Created);
        Assert.Contains(log.Messages, m => m.Contains(reason));
        await using var db = fresh.Open();
        Assert.Equal(0, await db.Posts.IgnoreQueryFilters().CountAsync());
        Assert.Equal(0, await db.MediaAssets.IgnoreQueryFilters().CountAsync());
    }

    private static async Task<DemoSeedResult> RunKnowledgeSeedAsync(FreshDb fresh, FakeEmbeddingClient? embeddings)
    {
        var scope = new TenantScope(Microsoft.Extensions.Logging.Abstractions.NullLogger<TenantScope>.Instance);
        await using var db = fresh.Open(scope);
        var indexer = embeddings is null ? null : new KnowledgeIndexer(new KnowledgeIndexRepository(db, scope), embeddings,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<KnowledgeIndexer>.Instance);
        return await DemoKnowledgeChallengeSeeder.RunAsync(db, scope, indexer, Monday, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
    }

    /// <summary>Ten Draft documents in two languages and three challenges, ranks only on the ended one, no points, and a second run adds nothing.</summary>
    [Fact]
    public async Task Knowledge_and_challenge_seed_writes_drafts_and_three_challenges_once()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());

        var first = await RunKnowledgeSeedAsync(fresh, embeddings: null);
        var second = await RunKnowledgeSeedAsync(fresh, embeddings: null);

        Assert.True(first.Created > 20);
        Assert.Equal(0, second.Created);
        await using var db = fresh.Open();
        var documents = await db.KnowledgeDocuments.IgnoreQueryFilters().ToListAsync();
        Assert.Equal(10, documents.Count);
        Assert.Equal(["ar", "en"], documents.Select(d => d.Language).Distinct().Order());
        Assert.All(documents, d => Assert.Equal(KnowledgeStatus.Draft, d.Status));

        var challenges = await db.Challenges.IgnoreQueryFilters().ToListAsync();
        Assert.Equal(2, challenges.Count(c => c.Status == ChallengeStatus.Active && c.StartsAt < Monday && c.EndsAt > Monday));
        var ended = Assert.Single(challenges, c => c.Status == ChallengeStatus.Ended);
        Assert.All(challenges, c => Assert.Null(c.MediaAssetId));

        var participants = await db.ChallengeParticipants.IgnoreQueryFilters().ToListAsync();
        var demoMember = DemoIds.For($"user:{DemoIds.DemoMemberEmail}");
        Assert.Single(participants, p => p.UserId == demoMember && p.ChallengeId != ended.Id);
        var ranked = participants.Where(p => p.ChallengeId == ended.Id).OrderByDescending(p => p.Score).ToList();
        Assert.Equal(Enumerable.Range(1, ranked.Count), ranked.Select(p => p.FinalRank!.Value));
        Assert.All(participants.Where(p => p.ChallengeId != ended.Id), p => Assert.Null(p.FinalRank));
        Assert.All(participants, p => Assert.Null(p.RewardTransactionId));
        Assert.Equal(0, await db.PointTransactions.IgnoreQueryFilters().CountAsync());
    }

    /// <summary>With an embedding client the documents are indexed, including the drafts of an earlier start without a key, and only once.</summary>
    [Fact]
    public async Task Knowledge_seed_indexes_drafts_once_a_key_is_there()
    {
        await using var fresh = await FreshDbAsync();
        await RunSeedAsync(fresh, NewPassword());
        await RunKnowledgeSeedAsync(fresh, embeddings: null);
        var embeddings = new FakeEmbeddingClient();

        await RunKnowledgeSeedAsync(fresh, embeddings);
        var calls = embeddings.Calls.Count;
        await RunKnowledgeSeedAsync(fresh, embeddings);

        Assert.Equal(10, calls);
        Assert.Equal(calls, embeddings.Calls.Count);
        await using var db = fresh.Open();
        Assert.Equal(10, await db.KnowledgeDocuments.IgnoreQueryFilters().CountAsync(d => d.Status == KnowledgeStatus.Indexed));
        Assert.Equal(10, await db.KnowledgeChunks.IgnoreQueryFilters().CountAsync());
    }

    private sealed class CapturingLogger : ILogger
    {
        public List<string> Messages { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Messages.Add(formatter(state, exception));
    }

    private static async Task<(int Users, int Workspaces, int Memberships, int Profiles, int Settings, int Rules, string Fingerprint)> CountsAsync(FreshDb fresh)
    {
        await using var db = fresh.Open();
        var memberships = await db.WorkspaceMemberships.AsNoTracking().OrderBy(m => m.Id).Select(m => m.Id + ":" + m.JoinedAt.Ticks + ":" + m.Status).ToListAsync();
        return (
            await db.Users.CountAsync(u => u.Email!.EndsWith("@demo.gymapp.test")),
            await db.Workspaces.CountAsync(w => w.Kind == WorkspaceKind.Managed),
            memberships.Count,
            await db.MemberProfiles.IgnoreQueryFilters().CountAsync(),
            await db.GymSettings.IgnoreQueryFilters().CountAsync(),
            await db.PointRules.IgnoreQueryFilters().CountAsync(),
            string.Join("|", memberships).GetHashCode().ToString());
    }
}
