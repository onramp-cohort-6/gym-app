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

    /// <summary>
    /// A missing flag or list is refused, and so are opening hours and amenities while they have no storage:
    /// nothing is saved, so no data is silently dropped.
    /// </summary>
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
            Request(hours: [new GymOpeningHoursDto(DayOfWeek.Monday, new TimeOnly(6, 0), new TimeOnly(22, 0))]),
            Request(amenities: ["Pool"]),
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
