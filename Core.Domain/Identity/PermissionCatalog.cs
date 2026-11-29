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
    }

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
        new(Ids.ChangelogWrite, Names.ChangelogWrite, "Publish, edit, and delete changelog releases")
    ];
}
