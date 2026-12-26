namespace Core.Domain.Identity;

public sealed record PermissionDefinition(Guid Id, string Name, string Description);

public static class PermissionCatalog
{
    public static class Names
    {
        public const string PermissionsRead = "permissions.read";
        public const string PermissionsCreate = "permissions.create";
        public const string PermissionsManage = "permissions.manage";

        public const string RolesManage = "roles.manage";

        public const string ActivityRead = "activity.read";

        public const string UsersRead = "users.read";
        public const string UsersCreate = "users.create";
        public const string UsersManage = "users.manage";
        public const string UsersDelete = "users.delete";
        public const string UsersForceAdd = "users.force-add";

        public const string NotificationsManage = "notifications.manage";

        public const string TicketsManage = "tickets.manage";

        public const string ChangelogRead = "changelog.read";
        public const string ChangelogWrite = "changelog.write";

        // Gym module (docs/gym/er-diagrams.md)
        public const string CheckInManage = "checkin.manage";
        public const string PointsAdjust = "points.adjust";
        public const string PointsRulesManage = "points.rules.manage";
        public const string ChallengesManage = "challenges.manage";
        public const string ShopManage = "shop.manage";
        public const string ShopFulfil = "shop.fulfil";
        public const string ServicesManage = "services.manage";
        public const string BookingsManage = "bookings.manage";
        public const string AvailabilityManage = "availability.manage";
        public const string ModerationManage = "moderation.manage";
        public const string MembershipsManage = "memberships.manage";
        public const string PaymentsRecord = "payments.record";
        public const string DashboardAccess = "dashboard.access";
        public const string KnowledgeManage = "knowledge.manage";
    }

    public static class Policies
    {
        public const string PermissionsRead = "Permission:" + Names.PermissionsRead;
        public const string PermissionsCreate = "Permission:" + Names.PermissionsCreate;
        public const string PermissionsManage = "Permission:" + Names.PermissionsManage;

        public const string RolesManage = "Permission:" + Names.RolesManage;

        public const string ActivityRead = "Permission:" + Names.ActivityRead;

        public const string UsersRead = "Permission:" + Names.UsersRead;
        public const string UsersCreate = "Permission:" + Names.UsersCreate;
        public const string UsersManage = "Permission:" + Names.UsersManage;
        public const string UsersDelete = "Permission:" + Names.UsersDelete;
        public const string UsersForceAdd = "Permission:" + Names.UsersForceAdd;

        public const string NotificationsManage = "Permission:" + Names.NotificationsManage;

        public const string TicketsManage = "Permission:" + Names.TicketsManage;

        public const string ChangelogRead = "Permission:" + Names.ChangelogRead;
        public const string ChangelogWrite = "Permission:" + Names.ChangelogWrite;

        public const string CheckInManage = "Permission:" + Names.CheckInManage;
        public const string PointsAdjust = "Permission:" + Names.PointsAdjust;
        public const string PointsRulesManage = "Permission:" + Names.PointsRulesManage;
        public const string ChallengesManage = "Permission:" + Names.ChallengesManage;
        public const string ShopManage = "Permission:" + Names.ShopManage;
        public const string ShopFulfil = "Permission:" + Names.ShopFulfil;
        public const string ServicesManage = "Permission:" + Names.ServicesManage;
        public const string BookingsManage = "Permission:" + Names.BookingsManage;
        public const string AvailabilityManage = "Permission:" + Names.AvailabilityManage;
        public const string ModerationManage = "Permission:" + Names.ModerationManage;
        public const string MembershipsManage = "Permission:" + Names.MembershipsManage;
        public const string PaymentsRecord = "Permission:" + Names.PaymentsRecord;
        public const string DashboardAccess = "Permission:" + Names.DashboardAccess;
        public const string KnowledgeManage = "Permission:" + Names.KnowledgeManage;
    }

    public static class Ids
    {
        public static readonly Guid PermissionsRead = Guid.Parse("00000000-0000-0000-0000-000000000101");
        public static readonly Guid PermissionsCreate = Guid.Parse("00000000-0000-0000-0000-000000000102");
        public static readonly Guid PermissionsManage = Guid.Parse("00000000-0000-0000-0000-000000000103");

        public static readonly Guid RolesManage = Guid.Parse("00000000-0000-0000-0000-000000000301");

        public static readonly Guid ActivityRead = Guid.Parse("00000000-0000-0000-0000-000000000401");

        public static readonly Guid UsersRead = Guid.Parse("00000000-0000-0000-0000-000000000501");
        public static readonly Guid UsersCreate = Guid.Parse("00000000-0000-0000-0000-000000000502");
        public static readonly Guid UsersManage = Guid.Parse("00000000-0000-0000-0000-000000000503");
        public static readonly Guid UsersDelete = Guid.Parse("00000000-0000-0000-0000-000000000504");
        public static readonly Guid UsersForceAdd = Guid.Parse("00000000-0000-0000-0000-000000000505");

        // Retired in Stage B (workspace tree removed): the workspaces.manage GUID
        // 00000000-0000-0000-0000-000000000601 must never be reused.

        public static readonly Guid NotificationsManage = Guid.Parse("00000000-0000-0000-0000-000000000801");

        public static readonly Guid TicketsManage = Guid.Parse("00000000-0000-0000-0000-000000001001");

        public static readonly Guid ChangelogRead = Guid.Parse("00000000-0000-0000-0000-000000001102");
        public static readonly Guid ChangelogWrite = Guid.Parse("00000000-0000-0000-0000-000000001103");

        public static readonly Guid CheckInManage = Guid.Parse("00000000-0000-0000-0000-000000001201");
        public static readonly Guid PointsAdjust = Guid.Parse("00000000-0000-0000-0000-000000001202");
        public static readonly Guid PointsRulesManage = Guid.Parse("00000000-0000-0000-0000-000000001203");
        public static readonly Guid ChallengesManage = Guid.Parse("00000000-0000-0000-0000-000000001204");
        public static readonly Guid ShopManage = Guid.Parse("00000000-0000-0000-0000-000000001205");
        public static readonly Guid ShopFulfil = Guid.Parse("00000000-0000-0000-0000-000000001206");
        public static readonly Guid ServicesManage = Guid.Parse("00000000-0000-0000-0000-000000001207");
        public static readonly Guid BookingsManage = Guid.Parse("00000000-0000-0000-0000-000000001208");
        public static readonly Guid AvailabilityManage = Guid.Parse("00000000-0000-0000-0000-000000001209");
        public static readonly Guid ModerationManage = Guid.Parse("00000000-0000-0000-0000-000000001210");
        public static readonly Guid MembershipsManage = Guid.Parse("00000000-0000-0000-0000-000000001211");
        public static readonly Guid PaymentsRecord = Guid.Parse("00000000-0000-0000-0000-000000001212");
        public static readonly Guid DashboardAccess = Guid.Parse("00000000-0000-0000-0000-000000001213");
        public static readonly Guid KnowledgeManage = Guid.Parse("00000000-0000-0000-0000-000000001214");
    }

    /// <summary>The permissions of the gym module. Only a gym (a Managed workspace) grants them, see
    /// <c>GymPermissionRule</c>.</summary>
    public static IReadOnlySet<string> Gym { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Names.CheckInManage, Names.PointsAdjust, Names.PointsRulesManage, Names.ChallengesManage, Names.ShopManage,
        Names.ShopFulfil, Names.ServicesManage, Names.BookingsManage, Names.AvailabilityManage, Names.ModerationManage,
        Names.MembershipsManage, Names.PaymentsRecord, Names.DashboardAccess, Names.KnowledgeManage,
    };

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Ids.PermissionsRead, Names.PermissionsRead, "View permissions"),
        new(Ids.PermissionsCreate, Names.PermissionsCreate, "Create resources"),
        new(Ids.PermissionsManage, Names.PermissionsManage, "Manage resources"),

        new(Ids.RolesManage, Names.RolesManage, "Manage roles and permissions"),

        new(Ids.ActivityRead, Names.ActivityRead, "View activity logs"),

        new(Ids.UsersRead, Names.UsersRead, "View users in scope"),
        new(Ids.UsersCreate, Names.UsersCreate, "Create users in scope"),
        new(Ids.UsersManage, Names.UsersManage, "Edit/reset passwords in scope"),
        new(Ids.UsersDelete, Names.UsersDelete, "Delete users in scope"),
        new(Ids.UsersForceAdd, Names.UsersForceAdd, "Create an account directly (force add) when the installation is in multi-organisation mode; without it people can only be invited"),

        new(Ids.NotificationsManage, Names.NotificationsManage, "Compose and manage notifications"),

        new(Ids.TicketsManage, Names.TicketsManage, "Manage and assign any ticket in scope"),

        new(Ids.ChangelogRead, Names.ChangelogRead, "View changelog releases"),
        new(Ids.ChangelogWrite, Names.ChangelogWrite, "Publish, edit, and delete changelog releases"),

        new(Ids.CheckInManage, Names.CheckInManage, "Accept, reject or enter member check-ins"),
        new(Ids.PointsAdjust, Names.PointsAdjust, "Give or take staff points (Manager and Admin only)"),
        new(Ids.PointsRulesManage, Names.PointsRulesManage, "Manage point rules and double-points windows"),
        new(Ids.ChallengesManage, Names.ChallengesManage, "Create and run challenges"),
        new(Ids.ShopManage, Names.ShopManage, "Manage shop categories and items"),
        new(Ids.ShopFulfil, Names.ShopFulfil, "Handle shop reservations"),
        new(Ids.ServicesManage, Names.ServicesManage, "Manage services, spaces and session series"),
        new(Ids.BookingsManage, Names.BookingsManage, "Approve or decline bookings"),
        new(Ids.AvailabilityManage, Names.AvailabilityManage, "Manage own coach availability and time off"),
        new(Ids.ModerationManage, Names.ModerationManage, "Review reports and moderate content"),
        new(Ids.MembershipsManage, Names.MembershipsManage, "Manage membership plans, subscriptions and dues"),
        new(Ids.PaymentsRecord, Names.PaymentsRecord, "Record member payments"),
        new(Ids.DashboardAccess, Names.DashboardAccess, "Open the staff web dashboard (members use the mobile app)"),
        new(Ids.KnowledgeManage, Names.KnowledgeManage, "Manage the knowledge base and answer assistant escalations"),
    ];
}
