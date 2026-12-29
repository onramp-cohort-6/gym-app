using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common;
using Core.Application.Features.Gyms.Commands.UpdateGymListing;
using Core.Application.Features.Gyms.Commands.UpdateGymSettings;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetGymListing;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>The directory listing of a gym (<c>GET/PUT /gyms/mine/listing</c>, M1.21-B), gym admin only.</summary>
[Collection("Integration")]
public sealed class GymListingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync(bool withSettings = true, WorkspaceKind kind = WorkspaceKind.Managed)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = "Asia/Beirut", Kind = kind };
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(gym);
            await seed.SaveChangesAsync();
        }

        if (withSettings)
        {
            await WithDbAsync(async db =>
            {
                db.GymSettings.Add(new GymSettings
                {
                    WorkspaceId = gym.Id,
                    JoinCode = "L" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant(),
                    CheckInQrToken = Guid.NewGuid().ToString("N"),
                    Phone = "+961 1 000 000",
                    CheckInRadiusMeters = 300,
                });
                await db.SaveChangesAsync();
                return true;
            });
        }

        return gym;
    }

    private async Task<User> SeedMemberAsync(Workspace gym, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"l-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var seed = SeedDb();
        seed.Users.Add(user);
        seed.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = id,
            WorkspaceId = gym.Id,
            RoleId = roleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        await seed.SaveChangesAsync();
        return user;
    }

    private async Task<T> WithDbAsync<T>(Func<CoreDbContext, Task<T>> action)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        using (scope.Bypass("test"))
        await using (var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope))
            return await action(db);
    }

    private Task<GymSettings?> ReadAsync(Guid gymId) =>
        WithDbAsync(db => db.GymSettings.AsNoTracking().SingleOrDefaultAsync(s => s.WorkspaceId == gymId));

    private static UpdateGymListingRequest Request(
        bool? isListed = true, string? city = "Beirut", string? address = "1 Main St", decimal? latitude = 33.8938m,
        decimal? longitude = 35.5018m, bool? showPhone = false, string? area = " Hamra ",
        IReadOnlyList<GymOpeningHoursDto>? hours = null, IReadOnlyList<string>? amenities = null) =>
        new(isListed, "A friendly gym", city, area, address, latitude, longitude, showPhone, hours ?? [], amenities ?? []);

    /// <summary>A gym is not listed and hides its phone by default, with or without a settings row.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_gym_is_not_listed_by_default(bool withSettings)
    {
        var gym = await SeedGymAsync(withSettings);
        var admin = await SeedMemberAsync(gym, AdminRoleId);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new GetGymListingQuery());

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.IsListed);
        Assert.False(result.Value.ShowPhone);
        Assert.Null(result.Value.City);
        Assert.Equal(gym.Name, result.Value.Name);
        Assert.Empty(result.Value.OpeningHours);
        Assert.Empty(result.Value.Amenities);
    }

    /// <summary>A gym admin lists the gym: the listing is stored and read back, and the other gym settings are kept.</summary>
    [Fact]
    public async Task Admin_lists_the_gym_and_other_settings_are_kept()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var saved = await ctx.Sender.Send(new UpdateGymListingCommand(Request(showPhone: true)));
        Assert.True(saved.IsSuccess, saved.IsSuccess ? "" : saved.Error.Code + ": " + saved.Error.Message);

        var read = (await ctx.Sender.Send(new GetGymListingQuery())).Value!;
        Assert.True(read.IsListed);
        Assert.True(read.ShowPhone);
        Assert.Equal("Beirut", read.City);
        Assert.Equal("Hamra", read.Area);
        Assert.Equal("1 Main St", read.Address);
        Assert.Equal(33.8938m, read.Latitude);
        Assert.Equal("+961 1 000 000", read.Phone);

        var row = (await ReadAsync(gym.Id))!;
        Assert.Equal(300, row.CheckInRadiusMeters);
        Assert.Equal("+961 1 000 000", row.Phone);
    }

    /// <summary>The first save of a gym without a settings row creates one.</summary>
    [Fact]
    public async Task Saving_without_a_settings_row_creates_it()
    {
        var gym = await SeedGymAsync(withSettings: false);
        var admin = await SeedMemberAsync(gym, AdminRoleId);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        Assert.True((await ctx.Sender.Send(new UpdateGymListingCommand(Request()))).IsSuccess);

        var row = (await ReadAsync(gym.Id))!;
        Assert.True(row.IsListed);
        Assert.NotEmpty(row.JoinCode);
    }

    /// <summary>Saving the gym settings leaves the listing columns alone.</summary>
    [Fact]
    public async Task Gym_settings_do_not_change_the_listing()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        Assert.True((await ctx.Sender.Send(new UpdateGymListingCommand(Request(showPhone: true)))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new UpdateGymSettingsCommand(new UpdateGymSettingsRequest(
            null, null, null, null, null, 200, 6, 10, 21, true)))).IsSuccess);

        var row = (await ReadAsync(gym.Id))!;
        Assert.True(row.IsListed);
        Assert.True(row.ShowPhone);
        Assert.Equal("Beirut", row.City);
        Assert.Equal("Hamra", row.Area);
    }

    /// <summary>Listing without a required public field is 422 Listing.Incomplete, naming the field, and nothing changes.</summary>
    [Theory]
    [InlineData("city")]
    [InlineData("address")]
    [InlineData("location")]
    public async Task A_gym_cannot_be_listed_without_its_required_fields(string missing)
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        var request = missing switch
        {
            "city" => Request(city: "  "),
            "address" => Request(address: null),
            _ => Request(latitude: null, longitude: null),
        };

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new UpdateGymListingCommand(request));

        Assert.Equal("Listing.Incomplete", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        string[] expected = missing == "location" ? ["latitude", "longitude"] : [missing];
        Assert.Equal(expected, result.Error.FieldErrors!.Keys.Order().ToArray());
        Assert.False((await ReadAsync(gym.Id))!.IsListed);
    }

    /// <summary>An unlisted gym may save an incomplete listing, and an empty field clears the stored value.</summary>
    [Fact]
    public async Task An_unlisted_listing_may_be_incomplete()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        Assert.True((await ctx.Sender.Send(new UpdateGymListingCommand(Request()))).IsSuccess);
        var result = await ctx.Sender.Send(new UpdateGymListingCommand(
            Request(isListed: false, city: null, address: "", latitude: null, longitude: null, area: null)));

        Assert.True(result.IsSuccess);
        var row = (await ReadAsync(gym.Id))!;
        Assert.False(row.IsListed);
        Assert.Null(row.City);
        Assert.Null(row.Area);
        Assert.Null(row.Address);
        Assert.Null(row.Latitude);
    }

    /// <summary>A city that is not a code of the fixed list is refused, also when the gym is not listed.</summary>
    [Theory]
    [InlineData("Paris", true)]
    [InlineData("beirut", false)]
    public async Task City_must_be_from_the_list(string city, bool isListed)
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new UpdateGymListingCommand(Request(isListed: isListed, city: city)));

        Assert.Equal("Listing.CityNotAllowed", result.Error.Code);
        Assert.Null((await ReadAsync(gym.Id))!.City);
    }

    /// <summary>A missing flag or list and an invalid field are refused, and nothing is saved.</summary>
    [Fact]
    public async Task Invalid_bodies_are_refused_and_change_nothing()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        UpdateGymListingRequest[] bodies =
        [
            Request(isListed: null),
            Request(showPhone: null),
            Request() with { OpeningHours = null },
            Request() with { Amenities = null },
            Request(area: new string('a', 101)),
            Request(longitude: null),
            Request(latitude: 91m),
        ];

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        foreach (var body in bodies)
        {
            var result = await ctx.Sender.Send(new UpdateGymListingCommand(body));
            Assert.Equal("Validation.Failed", result.Error.Code);
        }

        var row = (await ReadAsync(gym.Id))!;
        Assert.False(row.IsListed);
        Assert.Null(row.City);
    }

    private static GymOpeningHoursDto Range(DayOfWeek day, int opens, int closes) =>
        new(day, new TimeOnly(opens, 0), new TimeOnly(closes, 0));

    private Task<List<GymOpeningHours>> ReadHoursAsync(Guid gymId) => WithDbAsync(db =>
        db.GymOpeningHours.AsNoTracking().Where(h => h.WorkspaceId == gymId).ToListAsync());

    private Task<List<string>> ReadAmenitiesAsync(Guid gymId) => WithDbAsync(db =>
        db.GymAmenities.AsNoTracking().Where(a => a.WorkspaceId == gymId).Select(a => a.Code).ToListAsync());

    /// <summary>
    /// Hours and amenities are stored for the gym and read back ordered (hours by weekday then opening time, amenities
    /// in the order of the fixed list, duplicates dropped). Ranges may touch, and a day may run 00:00 to 23:59.
    /// </summary>
    [Fact]
    public async Task Hours_and_amenities_are_stored_and_read_back()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        GymOpeningHoursDto[] hours =
        [
            Range(DayOfWeek.Monday, 16, 22),
            Range(DayOfWeek.Monday, 6, 12),
            Range(DayOfWeek.Monday, 12, 14),
            new(DayOfWeek.Sunday, new TimeOnly(0, 0), new TimeOnly(23, 59)),
        ];

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var saved = await ctx.Sender.Send(new UpdateGymListingCommand(Request(hours: hours, amenities: ["Wifi", "Parking", "Wifi"])));
        Assert.True(saved.IsSuccess, saved.IsSuccess ? "" : saved.Error.Code + ": " + saved.Error.Message);
        var read = (await ctx.Sender.Send(new GetGymListingQuery())).Value!;

        GymOpeningHoursDto[] expected = [hours[3], hours[1], hours[2], hours[0]];
        Assert.Equal(expected, saved.Value!.OpeningHours);
        Assert.Equal(expected, read.OpeningHours);
        Assert.Equal(["Parking", "Wifi"], saved.Value.Amenities);
        Assert.Equal(["Parking", "Wifi"], read.Amenities);
        Assert.Equal(4, (await ReadHoursAsync(gym.Id)).Count);
        Assert.Equal(2, (await ReadAmenitiesAsync(gym.Id)).Count);
    }

    /// <summary>A save replaces the whole set, and empty arrays clear it.</summary>
    [Fact]
    public async Task A_save_replaces_hours_and_amenities()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);

        // One scope per save, as one request has.
        async Task<GymListingDto> SaveAsync(UpdateGymListingRequest request)
        {
            await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
            var result = await ctx.Sender.Send(new UpdateGymListingCommand(request));
            Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code + ": " + result.Error.Message);
            return result.Value!;
        }

        await SaveAsync(Request(hours: [Range(DayOfWeek.Monday, 6, 22)], amenities: ["Pool", "Sauna"]));
        var replaced = await SaveAsync(Request(hours: [Range(DayOfWeek.Friday, 8, 20)], amenities: ["Sauna", "Cafe"]));

        Assert.Equal([Range(DayOfWeek.Friday, 8, 20)], replaced.OpeningHours);
        Assert.Equal(["Sauna", "Cafe"], replaced.Amenities);

        await SaveAsync(Request());
        Assert.Empty(await ReadHoursAsync(gym.Id));
        Assert.Empty(await ReadAmenitiesAsync(gym.Id));
    }

    /// <summary>
    /// An invalid range is 422 Listing.InvalidHours: it closes at or before it opens, overlaps another range of the day,
    /// is a fourth range on one day, has no real weekday or is null. The stored listing is left as it was.
    /// </summary>
    [Theory]
    [InlineData("ends before start")]
    [InlineData("empty")]
    [InlineData("overlap")]
    [InlineData("four a day")]
    [InlineData("unknown day")]
    [InlineData("null entry")]
    public async Task Invalid_hours_are_refused(string reason)
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);
        GymOpeningHoursDto[] hours = reason switch
        {
            "ends before start" => [Range(DayOfWeek.Monday, 22, 6)],
            "empty" => [Range(DayOfWeek.Monday, 6, 6)],
            "overlap" => [Range(DayOfWeek.Monday, 6, 12), Range(DayOfWeek.Monday, 11, 14)],
            "four a day" => [Range(DayOfWeek.Monday, 1, 2), Range(DayOfWeek.Monday, 3, 4), Range(DayOfWeek.Monday, 5, 6), Range(DayOfWeek.Monday, 7, 8)],
            "unknown day" => [Range((DayOfWeek)7, 6, 12)],
            _ => [null!],
        };

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        Assert.True((await ctx.Sender.Send(new UpdateGymListingCommand(Request(hours: [Range(DayOfWeek.Tuesday, 6, 22)])))).IsSuccess);
        var result = await ctx.Sender.Send(new UpdateGymListingCommand(Request(city: "Tyre", hours: hours)));

        Assert.Equal("Listing.InvalidHours", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(DayOfWeek.Tuesday, Assert.Single(await ReadHoursAsync(gym.Id)).DayOfWeek);
        Assert.Equal("Beirut", (await ReadAsync(gym.Id))!.City);
    }

    /// <summary>An amenity that is not a code of the fixed list is 422 Listing.AmenityNotAllowed and nothing changes.</summary>
    [Theory]
    [InlineData("Helipad")]
    [InlineData("pool")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Amenities_must_be_from_the_list(string? code)
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new UpdateGymListingCommand(Request(amenities: ["Pool", code!])));

        Assert.Equal("Listing.AmenityNotAllowed", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Empty(await ReadAmenitiesAsync(gym.Id));
        Assert.Null((await ReadAsync(gym.Id))!.City);
    }

    /// <summary>
    /// Hours and amenities are gym scoped: one gym's save neither reads nor deletes another's, and a query without that
    /// gym in the session sees none of them.
    /// </summary>
    [Fact]
    public async Task Hours_and_amenities_are_tenant_isolated()
    {
        var first = await SeedGymAsync();
        var second = await SeedGymAsync();
        var firstAdmin = await SeedMemberAsync(first, AdminRoleId);
        var secondAdmin = await SeedMemberAsync(second, AdminRoleId);

        await using (var ctx = As(firstAdmin.Id, firstAdmin.Email!, workspaceId: first.Id))
            Assert.True((await ctx.Sender.Send(new UpdateGymListingCommand(
                Request(hours: [Range(DayOfWeek.Monday, 6, 22)], amenities: ["Pool"])))).IsSuccess);

        await using (var ctx = As(secondAdmin.Id, secondAdmin.Email!, workspaceId: second.Id))
        {
            var read = (await ctx.Sender.Send(new GetGymListingQuery())).Value!;
            Assert.Empty(read.OpeningHours);
            Assert.Empty(read.Amenities);
            Assert.True((await ctx.Sender.Send(new UpdateGymListingCommand(Request()))).IsSuccess);
        }

        Assert.Single(await ReadHoursAsync(first.Id));
        Assert.Single(await ReadAmenitiesAsync(first.Id));

        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        await using var db = new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
        Assert.Empty(await db.GymOpeningHours.ToListAsync());
        Assert.Empty(await db.GymAmenities.ToListAsync());
        scope.UseWorkspace(second.Id);
        Assert.Empty(await db.GymOpeningHours.ToListAsync());
        Assert.Empty(await db.GymAmenities.ToListAsync());
    }

    /// <summary>Two saves at once leave the hours and amenities of exactly one of them.</summary>
    [Fact]
    public async Task Concurrent_saves_do_not_mix()
    {
        var gym = await SeedGymAsync();
        var admin = await SeedMemberAsync(gym, AdminRoleId);

        for (var round = 0; round < 5; round++)
        {
            await using var one = As(admin.Id, admin.Email!, workspaceId: gym.Id);
            await using var two = As(admin.Id, admin.Email!, workspaceId: gym.Id);
            var results = await Task.WhenAll(
                one.Sender.Send(new UpdateGymListingCommand(Request(hours: [Range(DayOfWeek.Monday, 6, 22)], amenities: ["Pool", "Cafe"]))),
                two.Sender.Send(new UpdateGymListingCommand(Request(hours: [Range(DayOfWeek.Friday, 8, 20)], amenities: ["Pool", "Wifi"]))));
            Assert.All(results, r => Assert.True(r.IsSuccess));

            var day = Assert.Single(await ReadHoursAsync(gym.Id)).DayOfWeek;
            var expected = day == DayOfWeek.Monday ? new[] { "Cafe", "Pool" } : ["Pool", "Wifi"];
            Assert.Equal(expected, (await ReadAmenitiesAsync(gym.Id)).Order(StringComparer.Ordinal));
        }
    }

    /// <summary>Members and staff other than the gym admin can neither read nor change the listing.</summary>
    [Theory]
    [InlineData("Member")]
    [InlineData("Front desk")]
    [InlineData("Coach")]
    [InlineData("Manager")]
    public async Task Only_the_gym_admin_reads_and_changes_the_listing(string role)
    {
        var gym = await SeedGymAsync();
        var user = await SeedMemberAsync(gym, role switch
        {
            "Member" => GymRoles.MemberId,
            "Front desk" => GymRoles.FrontDeskId,
            "Coach" => GymRoles.CoachId,
            _ => GymRoles.ManagerId,
        });

        await using var ctx = As(user.Id, user.Email!, workspaceId: gym.Id);
        var read = await ctx.Sender.Send(new GetGymListingQuery());
        var write = await ctx.Sender.Send(new UpdateGymListingCommand(Request()));

        Assert.Equal("Workspace.NotAdmin", read.Error.Code);
        Assert.Equal("Workspace.NotAdmin", write.Error.Code);
        Assert.False((await ReadAsync(gym.Id))!.IsListed);
    }

    /// <summary>A Personal workspace is not a gym: its admin gets 403 Gym.NotAGym and no settings row is created.</summary>
    [Fact]
    public async Task A_personal_workspace_has_no_listing()
    {
        var personal = await SeedGymAsync(withSettings: false, kind: WorkspaceKind.Personal);
        var admin = await SeedMemberAsync(personal, AdminRoleId);

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: personal.Id);
        var read = await ctx.Sender.Send(new GetGymListingQuery());
        var write = await ctx.Sender.Send(new UpdateGymListingCommand(Request()));

        Assert.Equal("Gym.NotAGym", read.Error.Code);
        Assert.Equal("Gym.NotAGym", write.Error.Code);
        Assert.Null(await ReadAsync(personal.Id));
    }

    /// <summary>
    /// The listing is always the session gym's: an admin of one gym changes only that gym, and a session pointing at a
    /// gym where they are not a member is refused.
    /// </summary>
    [Fact]
    public async Task An_admin_cannot_reach_another_gym()
    {
        var own = await SeedGymAsync();
        var other = await SeedGymAsync();
        var admin = await SeedMemberAsync(own, AdminRoleId);

        await using (var ctx = As(admin.Id, admin.Email!, workspaceId: own.Id))
            Assert.True((await ctx.Sender.Send(new UpdateGymListingCommand(Request()))).IsSuccess);
        Assert.False((await ReadAsync(other.Id))!.IsListed);

        await using var foreign = As(admin.Id, admin.Email!, workspaceId: other.Id);
        var read = await foreign.Sender.Send(new GetGymListingQuery());
        var write = await foreign.Sender.Send(new UpdateGymListingCommand(Request()));

        Assert.Equal("Auth.WorkspaceAccessRevoked", read.Error.Code);
        Assert.Equal("Auth.WorkspaceAccessRevoked", write.Error.Code);
        Assert.False((await ReadAsync(other.Id))!.IsListed);
    }
}
