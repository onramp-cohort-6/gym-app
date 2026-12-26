using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;
using Core.Domain.Points;

namespace Core.Application.Features.Gyms;

/// <summary>Turns the stored member read model into the staff contract shapes.</summary>
internal static class GymMemberMapping
{
    public static MembershipStatus ToStored(GymMemberStatus status) => status switch
    {
        GymMemberStatus.Pending => MembershipStatus.Pending,
        GymMemberStatus.Active => MembershipStatus.Active,
        GymMemberStatus.Rejected => MembershipStatus.Rejected,
        _ => MembershipStatus.Left,
    };

    public static GymMemberStatus ToContract(MembershipStatus status) => status switch
    {
        MembershipStatus.Pending => GymMemberStatus.Pending,
        MembershipStatus.Active => GymMemberStatus.Active,
        MembershipStatus.Rejected => GymMemberStatus.Rejected,
        _ => GymMemberStatus.Left,
    };

    /// <summary>First and last name, else the username, else empty (same rule as the member's own profile).</summary>
    public static string DisplayName(GymMemberRecord r)
    {
        var name = $"{r.FirstName} {r.LastName}".Trim();
        return name.Length > 0 ? name : r.Username ?? string.Empty;
    }

    // The subscription status stays null until the membership tables exist (M2.0-B, #227).
    public static GymMemberRowDto ToRow(GymMemberRecord r) =>
        new(r.UserId, DisplayName(r), r.AvatarUrl, r.RoleName, r.Points, r.LastVisitAt, null);

    public static GymMemberDetailDto ToDetail(GymMemberRecord r) => new(
        r.UserId, r.FirstName ?? string.Empty, r.LastName ?? string.Empty, DisplayName(r), r.AvatarUrl, r.MemberNumber, r.RoleName,
        ToContract(r.Status), r.JoinedAt, r.Points, r.LifetimePoints, LevelName(r.LevelNumber), r.LastVisitAt, null, []);

    private static string LevelName(int levelNumber) =>
        (PointsCatalog.Levels.FirstOrDefault(l => l.LevelNumber == levelNumber) ?? PointsCatalog.Levels[0]).Name;
}
