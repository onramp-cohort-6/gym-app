namespace Core.Domain.Points;

/// <summary>
/// What the badge rules read about one member in one gym. <see cref="BuddyDays"/> stays 0 until the train-together partnerships exist,
/// so Training Buddy cannot be earned yet.
/// </summary>
public sealed record BadgeFacts(
    int AcceptedCheckIns, int StreakWeeks, bool HasComeback, int BuddyDays, int ActiveReferrals, int FinishedChallenges, int PodiumFinishes);

/// <summary>The eight badge rules (handbook section 4, card #220): what counts, and the target that earns it.</summary>
public static class BadgeRules
{
    public const int RegularWeeks = 4;
    public const int IronHabitWeeks = 12;

    /// <summary>Days after approval in which a referred member's first check-in makes the invite count for Recruiter.</summary>
    public const int RecruiterWindowDays = 30;

    /// <summary>How far the member is (never above the target) and what earns the badge. An unknown code is 0 of 1.</summary>
    public static (int Current, int Target) Progress(string code, BadgeFacts facts)
    {
        var (raw, target) = code switch
        {
            "FirstStep" => (facts.AcceptedCheckIns, 1),
            "Regular" => (facts.StreakWeeks, RegularWeeks),
            "IronHabit" => (facts.StreakWeeks, IronHabitWeeks),
            "Comeback" => (facts.HasComeback ? 1 : 0, 1),
            "TrainingBuddy" => (facts.BuddyDays, 1),
            "Recruiter" => (facts.ActiveReferrals, 1),
            "Challenger" => (facts.FinishedChallenges, 1),
            "Podium" => (facts.PodiumFinishes, 1),
            _ => (0, 1),
        };
        return (Math.Min(raw, target), target);
    }

    public static bool Qualifies(string code, BadgeFacts facts)
    {
        var (current, target) = Progress(code, facts);
        return current >= target;
    }
}
