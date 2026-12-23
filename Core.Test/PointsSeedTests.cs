using Microsoft.EntityFrameworkCore;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>The global levels and badges that the migration seeds. Expected values are written out, not read from the seed class.</summary>
[Collection("Integration")]
public sealed class PointsSeedTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>Exactly six levels exist, with the agreed names and lifetime-point thresholds.</summary>
    [Fact]
    public async Task Six_levels_are_seeded_with_their_thresholds()
    {
        await using var db = SeedDb();
        var levels = await db.Levels.OrderBy(l => l.LevelNumber).ToListAsync();

        Assert.Equal(
            [(1, "Rookie", 0), (2, "Starter", 500), (3, "Committed", 2000), (4, "Iron Regular", 4500), (5, "Gym Veteran", 7500), (6, "Club Captain", 12000)],
            levels.Select(l => (l.LevelNumber, l.Name, l.MinLifetimePoints)));
    }

    /// <summary>Exactly eight badges exist, with their codes, stable ids and no empty text.</summary>
    [Fact]
    public async Task Eight_badges_are_seeded_with_stable_ids()
    {
        await using var db = SeedDb();
        var badges = await db.Badges.OrderBy(b => b.Id).ToListAsync();

        Assert.Equal(
            [
                (Guid.Parse("00000000-0000-0000-0000-000000001301"), "FirstStep"),
                (Guid.Parse("00000000-0000-0000-0000-000000001302"), "Regular"),
                (Guid.Parse("00000000-0000-0000-0000-000000001303"), "IronHabit"),
                (Guid.Parse("00000000-0000-0000-0000-000000001304"), "Comeback"),
                (Guid.Parse("00000000-0000-0000-0000-000000001305"), "TrainingBuddy"),
                (Guid.Parse("00000000-0000-0000-0000-000000001306"), "Recruiter"),
                (Guid.Parse("00000000-0000-0000-0000-000000001307"), "Challenger"),
                (Guid.Parse("00000000-0000-0000-0000-000000001308"), "Podium"),
            ],
            badges.Select(b => (b.Id, b.Code)));
        Assert.All(badges, b =>
        {
            Assert.False(string.IsNullOrWhiteSpace(b.Name));
            Assert.False(string.IsNullOrWhiteSpace(b.Description));
            Assert.False(string.IsNullOrWhiteSpace(b.IconKey));
        });
    }
}
