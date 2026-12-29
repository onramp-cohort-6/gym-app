namespace Core.Domain.Points;

/// <summary>The weekly streak rule (ER v4.2, decided 2026-12-18): a gym-local week runs Monday to Sunday.</summary>
public static class StreakRules
{
    /// <summary>Accepted check-ins in a week that make it count toward the streak.</summary>
    public const int QualifyingVisits = 3;

    /// <summary>A week with no visit breaks the streak, 1 or 2 visits keep it, 3 or more add 1 (one week adds at most 1).</summary>
    public static (int Streak, int Best) Apply(int streak, int best, int visits)
    {
        var next = visits switch
        {
            <= 0 => 0,
            < QualifyingVisits => streak,
            _ => streak + 1,
        };
        return (next, Math.Max(best, next));
    }
}
