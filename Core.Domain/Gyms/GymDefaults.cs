using Core.Domain.Points;

namespace Core.Domain.Gyms;

/// <summary>Constants of the gym module that must stay stable (they name seeded rows).</summary>
public static class GymDefaults
{
    /// <summary>Role a person gets when joining a gym with its join code: the seeded Member role.</summary>
    public static Guid JoinRoleId => GymRoles.MemberId;

    /// <summary>Time zone of a new gym.</summary>
    public const string TimeZone = "Asia/Beirut";

    /// <summary>The point rules every new gym starts with (handbook section 12, Seed A). A gym can change them.</summary>
    public static IReadOnlyList<(string Code, int Points, bool IsEnabled)> PointRules { get; } =
    [
        (PointRuleCodes.CheckIn, 50, true),
        (PointRuleCodes.Streak3, 0, true),
        (PointRuleCodes.Streak4, 40, true),
        (PointRuleCodes.Streak5, 75, true),
        (PointRuleCodes.Visit6, 100, false),
        (PointRuleCodes.Visit7, 125, false),
        (PointRuleCodes.Comeback14, 50, true),
        (PointRuleCodes.ChallengeTop3, 250, true),
        (PointRuleCodes.BuddyDay, 35, false),
    ];
}
