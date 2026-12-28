using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Memberships.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>M1 gym administration samples: settings, member rows and details, dashboard tiles.</summary>
public static class GymAdminSamples
{
    public static readonly GymSettingsDto Settings = new(Address, Phone, Description, Latitude, Longitude, 150, 12, 7, 14, JoinRequiresApproval: true);

    private static readonly (SampleMember Member, int Points, int Lifetime, string Level, DateTimeOffset? LastVisit, SubscriptionDto? Subscription)[] Rows =
    [
        (Layla, 1240, 3860, "Gold", Now.AddHours(-26), MembershipSamples.LaylaYearly),
        (Omar, 310, 910, "Silver", Now.AddDays(-3), MembershipSamples.OmarMonthly),
        (Sara, 85, 1420, "Silver", Now.AddDays(-12), MembershipSamples.SaraQuarterly),
        (Karim, 40, 260, "Bronze", Now.AddDays(-58), MembershipSamples.KarimMonthly),
        (Nour, 520, 640, "Silver", Now.AddHours(-3), MembershipSamples.NourMonthly),
        (Rami, 15, 15, "Bronze", null, null),
        (Maya, 0, 0, "Bronze", null, null),
        (Hadi, 0, 0, "Bronze", null, null),
    ];

    public static readonly IReadOnlyList<GymMemberRowDto> MemberRows =
        Rows.Select(r => new GymMemberRowDto(r.Member.UserId, r.Member.DisplayName, r.Member.AvatarUrl, r.Member.RoleName, r.Points, r.LastVisit, r.Subscription?.Status)).ToList();

    /// <summary>The member with <paramref name="userId"/>; an unknown id gets the first sample (stubs never 404).</summary>
    public static GymMemberDetailDto Detail(Guid userId)
    {
        var r = Rows.FirstOrDefault(x => x.Member.UserId == userId);
        if (r.Member is null) r = Rows[0];
        var m = r.Member;
        return new(m.UserId, m.FirstName, m.LastName, m.DisplayName, m.AvatarUrl, m.MemberNumber, m.RoleName, GymMemberStatus.Active,
            new DateTimeOffset(2025, 9, 4, 10, 0, 0, TimeSpan.Zero), r.Points, r.Lifetime, r.Level, r.LastVisit, r.Subscription,
            MembershipSamples.Dues.Where(d => d.Member.UserId == m.UserId && d.Status is DueStatus.Open or DueStatus.Overdue).ToList());
    }

    public static IReadOnlyList<MemberLookupDto> Lookup(string? search) =>
        Everyone.Where(m => string.IsNullOrWhiteSpace(search)
                            || m.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase)
                            || (m.MemberNumber?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))
            .Take(20).Select(m => new MemberLookupDto(m.UserId, m.DisplayName, m.AvatarUrl, m.MemberNumber)).ToList();

    private static readonly SampleMember Jad = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000009"), "Jad", "Haddad", null, "Member");
    private static readonly SampleMember Lina = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000010"), "Lina", "Saab", null, "Member");
    private static readonly SampleMember Tarek = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000011"), "Tarek", "Fakhoury", null, "Member");

    /// <summary>Join requests: two pending (one through Layla's invite code), one rejected by the front desk.</summary>
    public static readonly IReadOnlyList<JoinRequestRowDto> JoinRequests =
    [
        new(Jad.UserId, Jad.DisplayName, Jad.AvatarUrl, Now.AddHours(-2), GymMemberStatus.Pending, Layla.DisplayName, null, null, false),
        new(Lina.UserId, Lina.DisplayName, Lina.AvatarUrl, Now.AddHours(-20), GymMemberStatus.Pending, null, null, null, false),
        new(Tarek.UserId, Tarek.DisplayName, Tarek.AvatarUrl, Now.AddDays(-3), GymMemberStatus.Rejected, null, Now.AddDays(-2), Maya.DisplayName, false),
    ];

    public static readonly GymDashboardDto Dashboard = new(MembersToday: 64, CheckInsToday: 71, BookingsToday: 18, OverdueDues: 9, OpenReports: 2, ComebackReturned: 6, ComebackTracking: 14);
}
