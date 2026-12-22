using Core.Domain.Identity;

namespace Core.Domain.Gyms;

/// <summary>
/// The default gym roles (global templates, WorkspaceId null) with stable ids, so re-running the seed is idempotent.
/// The seeded Admin (level 1) and User (level 2) roles of the starter are unchanged. Higher level number = lower rank.
/// </summary>
public static class GymRoles
{
    public static readonly Guid ManagerId = Guid.Parse("00000000-0000-0000-0000-000000000003");
    public static readonly Guid CoachId = Guid.Parse("00000000-0000-0000-0000-000000000004");
    public static readonly Guid FrontDeskId = Guid.Parse("00000000-0000-0000-0000-000000000005");
    public static readonly Guid MemberId = Guid.Parse("00000000-0000-0000-0000-000000000006");

    public sealed record RoleSeed(Guid Id, string Name, string Description, int Level, IReadOnlyList<Guid> PermissionIds);

    /// <summary>
    /// Only Manager and Admin may give staff points. Coach and Front desk have no <c>users.read</c> until the coach
    /// visibility question (name and photo only, or full details) is decided.
    /// </summary>
    public static IReadOnlyList<RoleSeed> All { get; } =
    [
        new(ManagerId, "Manager", "Runs the gym day to day", 2,
        [
            PermissionCatalog.Ids.UsersRead, PermissionCatalog.Ids.UsersCreate, PermissionCatalog.Ids.UsersManage,
            PermissionCatalog.Ids.ActivityRead, PermissionCatalog.Ids.NotificationsManage, PermissionCatalog.Ids.ChangelogRead,
            PermissionCatalog.Ids.CheckInManage, PermissionCatalog.Ids.PointsAdjust, PermissionCatalog.Ids.PointsRulesManage,
            PermissionCatalog.Ids.ChallengesManage, PermissionCatalog.Ids.ShopManage, PermissionCatalog.Ids.ShopFulfil,
            PermissionCatalog.Ids.ServicesManage, PermissionCatalog.Ids.BookingsManage, PermissionCatalog.Ids.AvailabilityManage,
            PermissionCatalog.Ids.ModerationManage, PermissionCatalog.Ids.MembershipsManage, PermissionCatalog.Ids.PaymentsRecord, PermissionCatalog.Ids.DashboardAccess,
            PermissionCatalog.Ids.KnowledgeManage,
        ]),
        new(CoachId, "Coach", "Trains members and manages own availability", 3,
        [
            PermissionCatalog.Ids.ChangelogRead, PermissionCatalog.Ids.AvailabilityManage, PermissionCatalog.Ids.DashboardAccess,
        ]),
        new(FrontDeskId, "Front desk", "Checks members in and handles the counter", 3,
        [
            PermissionCatalog.Ids.ChangelogRead, PermissionCatalog.Ids.CheckInManage, PermissionCatalog.Ids.ShopFulfil,
            PermissionCatalog.Ids.BookingsManage, PermissionCatalog.Ids.PaymentsRecord, PermissionCatalog.Ids.DashboardAccess,
        ]),
        new(MemberId, "Member", "A person who joined the gym", 4,
        [
            PermissionCatalog.Ids.ChangelogRead,
        ]),
    ];
}
