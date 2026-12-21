using Core.Domain.Identity;
using Core.Infrastructure.Services;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>Integration tests (real PostgreSQL) for <see cref="GymTimeZoneProvider"/>, which reads <c>Workspace.TimeZone</c>.</summary>
[Collection("Integration")]
public sealed class GymTimeZoneProviderTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Guid> SeedGymAsync(string? timeZone)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = timeZone };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        await seed.SaveChangesAsync();
        return gym.Id;
    }

    /// <summary>The provider returns the zone stored on the workspace, and it converts 18:00 Beirut to 16:00 UTC.</summary>
    [Fact]
    public async Task Returns_the_zone_stored_on_the_workspace()
    {
        var id = await SeedGymAsync("Asia/Beirut");
        await using var db = SeedDb();

        var zone = await new GymTimeZoneProvider(db).GetAsync(id);

        Assert.True(zone.IsSuccess);
        Assert.Equal("Asia/Beirut", zone.Value!.Id);
        var utc = Core.Application.Common.GymTime.GymTime.ToUtc(new DateOnly(2026, 1, 15), new TimeOnly(18, 0), zone.Value);
        Assert.Equal(new DateTimeOffset(2026, 1, 15, 16, 0, 0, TimeSpan.Zero), utc.Value);
    }

    /// <summary>A gym with no time zone is 422 Gym.TimeZoneRequired.</summary>
    [Fact]
    public async Task Gym_without_a_zone_is_required()
    {
        var id = await SeedGymAsync(null);
        await using var db = SeedDb();

        var zone = await new GymTimeZoneProvider(db).GetAsync(id);

        Assert.Equal("Gym.TimeZoneRequired", zone.Error.Code);
    }

    /// <summary>A stored id that is not a real zone is 422 Gym.TimeZoneInvalid.</summary>
    [Fact]
    public async Task Gym_with_a_bad_zone_is_invalid()
    {
        var id = await SeedGymAsync("Not/AZone");
        await using var db = SeedDb();

        var zone = await new GymTimeZoneProvider(db).GetAsync(id);

        Assert.Equal("Gym.TimeZoneInvalid", zone.Error.Code);
    }

    /// <summary>An unknown gym id is 404 Gym.NotFound.</summary>
    [Fact]
    public async Task Unknown_gym_is_not_found()
    {
        await using var db = SeedDb();

        var zone = await new GymTimeZoneProvider(db).GetAsync(Guid.NewGuid());

        Assert.Equal("Gym.NotFound", zone.Error.Code);
    }

    /// <summary>The answer is remembered for the scope: a later change in the database is not read again.</summary>
    [Fact]
    public async Task Answer_is_remembered_for_the_scope()
    {
        var id = await SeedGymAsync("Asia/Beirut");
        await using var db = SeedDb();
        var provider = new GymTimeZoneProvider(db);
        await provider.GetAsync(id);

        await using (var other = SeedDb())
        {
            var gym = await other.Workspaces.FindAsync(id);
            gym!.TimeZone = "Europe/Paris";
            await other.SaveChangesAsync();
        }

        Assert.Equal("Asia/Beirut", (await provider.GetAsync(id)).Value!.Id);
    }
}
