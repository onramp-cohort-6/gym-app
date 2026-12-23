namespace Core.Domain.Points;

/// <summary>
/// The levels and badges the platform seeds for every gym. Badge ids are stable, so re-running the seed is idempotent.
/// </summary>
public static class PointsCatalog
{
    public static IReadOnlyList<Level> Levels { get; } =
    [
        new() { LevelNumber = 1, Name = "Rookie", MinLifetimePoints = 0 },
        new() { LevelNumber = 2, Name = "Starter", MinLifetimePoints = 500 },
        new() { LevelNumber = 3, Name = "Committed", MinLifetimePoints = 2000 },
        new() { LevelNumber = 4, Name = "Iron Regular", MinLifetimePoints = 4500 },
        new() { LevelNumber = 5, Name = "Gym Veteran", MinLifetimePoints = 7500 },
        new() { LevelNumber = 6, Name = "Club Captain", MinLifetimePoints = 12000 },
    ];

    public static IReadOnlyList<Badge> Badges { get; } =
    [
        Seed("00000000-0000-0000-0000-000000001301", "FirstStep", "First Step", "Complete your first check-in at the gym."),
        Seed("00000000-0000-0000-0000-000000001302", "Regular", "Regular", "Train at least 3 times a week, 4 weeks in a row."),
        Seed("00000000-0000-0000-0000-000000001303", "IronHabit", "Iron Habit", "Train at least 3 times a week, 12 weeks in a row."),
        Seed("00000000-0000-0000-0000-000000001304", "Comeback", "Comeback", "Return to regular training after a break of 14 days or more."),
        Seed("00000000-0000-0000-0000-000000001305", "TrainingBuddy", "Training Buddy", "Train together with a matched partner."),
        Seed("00000000-0000-0000-0000-000000001306", "Recruiter", "Recruiter", "Bring a new member to the gym with your invite code."),
        Seed("00000000-0000-0000-0000-000000001307", "Challenger", "Challenger", "Complete a gym challenge."),
        Seed("00000000-0000-0000-0000-000000001308", "Podium", "Podium", "Finish in the top 3 of a gym challenge."),
    ];

    private static Badge Seed(string id, string code, string name, string description) => new()
    {
        Id = Guid.Parse(id), Code = code, Name = name, Description = description, IconKey = $"badge-{code.ToLowerInvariant()}",
    };
}
