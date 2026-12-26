using System.Security.Cryptography;
using System.Text;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>
/// The fixed ids and addresses of the demo world (S0.15B). Every id is derived from a name, so running the seed on any
/// database gives the same ids and later demo seeds (bookings, check-ins, memberships) can point at them. Emails use the
/// reserved <c>.test</c> domain: they can never receive real mail. The demo password is NOT here: it comes only from
/// configuration (<c>Seed:DemoPassword</c>).
/// </summary>
public static class DemoIds
{
    /// <summary>Email domain of every demo user (reserved <c>.test</c> TLD, never delivers).</summary>
    public const string EmailDomain = "demo.gymapp.test";

    /// <summary>Seed for every random choice, so two runs make the same people.</summary>
    public const int RandomSeed = 197;

    /// <summary>A stable id for a name (the first 16 bytes of its SHA-256).</summary>
    public static Guid For(string name)
        => new(SHA256.HashData(Encoding.UTF8.GetBytes("gymapp-demo:" + name))[..16]);

    /// <summary>The three demo gyms.</summary>
    public static IReadOnlyList<DemoGym> Gyms { get; } =
    [
        new(1, "forge", "Iron Forge Fitness", "Iron Forge Fitness", "FORGE234", MemberCount: 30, RequiresApproval: true, PendingCount: 2),
        new(2, "qimma", "نادي القمة", "نادي القمة", "QIMMA567", MemberCount: 15, RequiresApproval: true, PendingCount: 1),
        new(3, "cedar", "Cedar Studio | ستوديو الأرز", "Cedar Studio", "CEDAR789", MemberCount: 10, RequiresApproval: false, PendingCount: 0),
    ];

    public static Guid GymId(DemoGym gym) => For($"gym:{gym.Slug}");

    /// <summary>The four staff accounts of a gym, in role order.</summary>
    public static string StaffEmail(DemoGym gym, string role) => $"{role}.{gym.Slug}@{EmailDomain}";

    public static readonly string[] StaffRoles = ["admin", "manager", "coach", "frontdesk"];

    /// <summary>Member <paramref name="number"/> (1-based) of a gym. Member 2 of Iron Forge is also a member of the second gym.</summary>
    public static string MemberEmail(DemoGym gym, int number) => $"member{number:00}.{gym.Slug}@{EmailDomain}";

    public static string PendingEmail(DemoGym gym, int number) => $"pending{number:00}.{gym.Slug}@{EmailDomain}";

    /// <summary>The demo member who signs in to Iron Forge as a plain member (Member role).</summary>
    public static string DemoMemberEmail => MemberEmail(Gyms[0], 1);

    /// <summary>The demo member who belongs to two gyms (Iron Forge and the second gym), to try the gym switcher.</summary>
    public static string TwoGymMemberEmail => MemberEmail(Gyms[0], 2);

    /// <summary>Iron Forge member whose referral is already past its first check-in window (the points are paid by a later seed).</summary>
    public static int ReferralPaidMemberNumber => 5;

    /// <summary>Iron Forge member who joined by the same referrer a few days ago and has not checked in yet.</summary>
    public static int ReferralWaitingMemberNumber => 6;

    /// <summary>Iron Forge member whose invite code both referred members used.</summary>
    public static int ReferrerMemberNumber => 3;
}

/// <summary>One demo gym: <paramref name="Slug"/> names its accounts, <paramref name="JoinCode"/> is its fixed join code.</summary>
public sealed record DemoGym(
    int Number, string Slug, string Name, string DisplayName, string JoinCode, int MemberCount, bool RequiresApproval, int PendingCount);
