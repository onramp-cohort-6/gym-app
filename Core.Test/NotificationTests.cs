using Core.Application.Features.Notifications.Commands.ArchiveNotification;
using Core.Application.Features.Notifications.Commands.DeleteUserNotification;
using Core.Application.Features.Notifications.Commands.MarkAllNotificationsRead;
using Core.Application.Features.Notifications.Commands.MarkNotificationRead;
using Core.Application.Features.Notifications.Commands.SendNotification;
using Core.Application.Features.Notifications.Queries.GetNotifications;
using Core.Application.Features.Notifications.Queries.GetSentNotificationById;
using Core.Application.Features.Notifications.Queries.GetSentNotifications;
using Core.Application.Features.Notifications.Queries.GetUnreadCount;
using Core.Domain.Identity;
using Core.Domain.Notifications;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

[Collection("Integration")]
public sealed class NotificationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── 1. All scope — every active user gets a UserNotification row ──────────

    [Fact]
    public async Task Send_All_scope_creates_row_for_every_active_user()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var userA  = MakeUser(UserRoleId, workspace.Id, $"ua-{Uid()}");
        var userB  = MakeUser(UserRoleId, workspace.Id, $"ub-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, userA, userB);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title:     "Hello all",
            Body:      "Broadcast body",
            Type:      NotificationType.Info,
            Icon:      null,
            Link:      null,
            Metadata:  null,
            Channels:  NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.All, null, null),
            ScheduledAt: null,
            ExpiresAt:   null));

        Assert.True(result.IsSuccess);

        await using var verify = SeedDb();
        var rows = verify.UserNotifications.Where(un => un.NotificationId == result.Value!).ToList();

        Assert.Contains(rows, r => r.UserId == userA.Id);
        Assert.Contains(rows, r => r.UserId == userB.Id);
        Assert.Contains(rows, r => r.UserId == admin.Id);
    }

    // ── 2. ByWorkspace scope — only users in that workspace get a row ──────────────

    [Fact]
    public async Task Send_ByWorkspace_scope_delivers_only_to_targeted_workspace()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin   = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var userInA = MakeUser(UserRoleId, workspaceA.Id, $"ua-{Uid()}");
        var userInB = MakeUser(UserRoleId, workspaceB.Id, $"ub-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.AddRange(admin, userInA, userInB);
        // A4: ByWorkspace resolves recipients through memberships, not User.WorkspaceId —
        // userInA needs a real membership row to be reachable.
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userInA.Id, WorkspaceId = workspaceA.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title:     "Workspace A only",
            Body:      "Body",
            Type:      NotificationType.Info,
            Icon:      null,
            Link:      null,
            Metadata:  null,
            Channels:  NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByWorkspace, [workspaceA.Id], null),
            ScheduledAt: null,
            ExpiresAt:   null));

        Assert.True(result.IsSuccess);

        await using var verify = SeedDb();
        var rows = verify.UserNotifications.Where(un => un.NotificationId == result.Value!).ToList();

        Assert.Contains(rows,    r => r.UserId == userInA.Id);
        Assert.DoesNotContain(rows, r => r.UserId == userInB.Id);
    }

    // ── 3. ByUser scope — exactly the listed users get rows ──────────────────

    [Fact]
    public async Task Send_ByUser_scope_creates_exactly_the_specified_rows()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var userA  = MakeUser(UserRoleId, workspace.Id, $"ua-{Uid()}");
        var userB  = MakeUser(UserRoleId, workspace.Id, $"ub-{Uid()}");
        var userC  = MakeUser(UserRoleId, workspace.Id, $"uc-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, userA, userB, userC);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title:     "Direct",
            Body:      "Body",
            Type:      NotificationType.Info,
            Icon:      null,
            Link:      null,
            Metadata:  null,
            Channels:  NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByUser, null, [userA.Id, userB.Id]),
            ScheduledAt: null,
            ExpiresAt:   null));

        Assert.True(result.IsSuccess);

        await using var verify = SeedDb();
        var rows = verify.UserNotifications.Where(un => un.NotificationId == result.Value!).ToList();

        Assert.Equal(2, rows.Count);
        Assert.Contains(rows,    r => r.UserId == userA.Id);
        Assert.Contains(rows,    r => r.UserId == userB.Id);
        Assert.DoesNotContain(rows, r => r.UserId == userC.Id);
    }

    // ── 4. Inbox isolation — users see only their own notifications ───────────

    [Fact]
    public async Task GetNotifications_returns_only_callers_own_items()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var userA  = MakeUser(UserRoleId, workspace.Id, $"ua-{Uid()}");
        var userB  = MakeUser(UserRoleId, workspace.Id, $"ub-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, userA, userB);
        await db.SaveChangesAsync();

        // Send one notification to userA only
        await using var adminCtx = As(admin.Id, admin.Email);
        var sendResult = await adminCtx.Sender.Send(new SendNotificationCommand(
            Title: "For A only", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByUser, null, [userA.Id]),
            ScheduledAt: null, ExpiresAt: null));
        Assert.True(sendResult.IsSuccess);

        // userA sees it
        await using var ctxA = As(userA.Id, userA.Email);
        var resultA = await ctxA.Sender.Send(new GetNotificationsQuery(null, null));
        Assert.True(resultA.IsSuccess);
        Assert.Contains(resultA.Value!.Items, i => i.NotificationId == sendResult.Value!);

        // userB does not
        await using var ctxB = As(userB.Id, userB.Email);
        var resultB = await ctxB.Sender.Send(new GetNotificationsQuery(null, null));
        Assert.True(resultB.IsSuccess);
        Assert.DoesNotContain(resultB.Value!.Items, i => i.NotificationId == sendResult.Value!);
    }

    // ── 5. Unread filter returns only unread items ────────────────────────────

    [Fact]
    public async Task GetNotifications_unread_filter_returns_only_unread()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var user   = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, user);
        await db.SaveChangesAsync();

        // Send two notifications to user
        await using var adminCtx = As(admin.Id, admin.Email);
        var r1 = await adminCtx.Sender.Send(NotifCmd("N1", user.Id));
        var r2 = await adminCtx.Sender.Send(NotifCmd("N2", user.Id));
        Assert.True(r1.IsSuccess && r2.IsSuccess);

        // Mark first as read
        await using var userCtx = As(user.Id, user.Email);
        var inbox = await userCtx.Sender.Send(new GetNotificationsQuery(null, null));
        var un1 = inbox.Value!.Items.First(i => i.NotificationId == r1.Value!);
        var markResult = await userCtx.Sender.Send(new MarkNotificationReadCommand(un1.Id));
        Assert.True(markResult.IsSuccess);

        // Unread filter must contain only the second
        await using var filterCtx = As(user.Id, user.Email);
        var unreadResult = await filterCtx.Sender.Send(new GetNotificationsQuery("unread", null));
        Assert.True(unreadResult.IsSuccess);
        Assert.DoesNotContain(unreadResult.Value!.Items, i => i.NotificationId == r1.Value!);
        Assert.Contains(unreadResult.Value!.Items,    i => i.NotificationId == r2.Value!);
    }

    // ── 6. Mark one as read ───────────────────────────────────────────────────

    [Fact]
    public async Task MarkRead_sets_IsRead_and_ReadAt()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var user   = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, user);
        await db.SaveChangesAsync();

        await using var adminCtx = As(admin.Id, admin.Email);
        var send = await adminCtx.Sender.Send(NotifCmd("Mark me", user.Id));
        Assert.True(send.IsSuccess);

        await using var userCtx = As(user.Id, user.Email);
        var inbox = await userCtx.Sender.Send(new GetNotificationsQuery(null, null));
        var row = inbox.Value!.Items.Single(i => i.NotificationId == send.Value!);

        var markResult = await userCtx.Sender.Send(new MarkNotificationReadCommand(row.Id));
        Assert.True(markResult.IsSuccess);

        await using var verify = SeedDb();
        var un = verify.UserNotifications.Single(un => un.Id == row.Id);
        Assert.True(un.IsRead);
        Assert.NotNull(un.ReadAt);
    }

    // ── 7. Mark all as read → unread count becomes 0 ─────────────────────────

    [Fact]
    public async Task MarkAllRead_leaves_unread_count_at_zero()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var user   = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, user);
        await db.SaveChangesAsync();

        // Send 3 notifications
        await using var adminCtx = As(admin.Id, admin.Email);
        foreach (var title in new[] { "A", "B", "C" })
            Assert.True((await adminCtx.Sender.Send(NotifCmd(title, user.Id))).IsSuccess);

        await using var userCtx = As(user.Id, user.Email);
        var markAll = await userCtx.Sender.Send(new MarkAllNotificationsReadCommand());
        Assert.True(markAll.IsSuccess);

        await using var countCtx = As(user.Id, user.Email);
        var countResult = await countCtx.Sender.Send(new GetUnreadCountQuery());
        Assert.True(countResult.IsSuccess);
        Assert.Equal(0, countResult.Value!);
    }

    // ── 8. Delete sent notification — soft-deletes and removes from inbox ─────

    [Fact]
    public async Task DeleteSent_superadmin_soft_deletes_and_inbox_excludes_it()
    {
        var workspace   = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var superAdmin = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var user       = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(superAdmin, user);
        await db.SaveChangesAsync();

        await using var adminCtx = As(superAdmin.Id, superAdmin.Email);
        var send = await adminCtx.Sender.Send(NotifCmd("To delete", user.Id));
        Assert.True(send.IsSuccess);

        var deleteResult = await adminCtx.Sender.Send(
            new Core.Application.Features.Notifications.Commands.DeleteSentNotification.DeleteSentNotificationCommand(
                send.Value!));
        Assert.True(deleteResult.IsSuccess);

        // Notification is soft-deleted in DB
        await using var verify = SeedDb();
        Assert.True(verify.Notifications.Single(n => n.Id == send.Value!).IsDeleted);

        // User's inbox no longer shows it
        await using var userCtx = As(user.Id, user.Email);
        var inbox = await userCtx.Sender.Send(new GetNotificationsQuery(null, null));
        Assert.True(inbox.IsSuccess);
        Assert.DoesNotContain(inbox.Value!.Items, i => i.NotificationId == send.Value!);
    }

    // ── 9. Non-admin gets 403 on send ─────────────────────────────────────────

    [Fact]
    public async Task Send_regular_user_gets_forbidden()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var user   = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title: "Unauthorized", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.All, null, null),
            ScheduledAt: null, ExpiresAt: null));

        Assert.False(result.IsSuccess);
        Assert.Equal(Core.Application.Common.ErrorType.Forbidden, result.Error.Type);
    }

    // ── 10. Unread count returns the correct number ───────────────────────────

    [Fact]
    public async Task GetUnreadCount_matches_actual_unread_row_count()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var user   = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, user);
        await db.SaveChangesAsync();

        // Send 4 notifications
        await using var adminCtx = As(admin.Id, admin.Email);
        var ids = new List<Guid>();
        foreach (var title in new[] { "N1", "N2", "N3", "N4" })
        {
            var r = await adminCtx.Sender.Send(NotifCmd(title, user.Id));
            Assert.True(r.IsSuccess);
            ids.Add(r.Value!);
        }

        // Mark 2 as read
        await using var userCtx = As(user.Id, user.Email);
        var inbox = await userCtx.Sender.Send(new GetNotificationsQuery(null, null));
        var toRead = inbox.Value!.Items.Where(i => ids.Take(2).Contains(i.NotificationId)).ToList();
        foreach (var row in toRead)
        {
            await using var rc = As(user.Id, user.Email);
            Assert.True((await rc.Sender.Send(new MarkNotificationReadCommand(row.Id))).IsSuccess);
        }

        await using var countCtx = As(user.Id, user.Email);
        var countResult = await countCtx.Sender.Send(new GetUnreadCountQuery());
        Assert.True(countResult.IsSuccess);
        Assert.Equal(2, countResult.Value!);
    }

    // ── 11. GetSentNotifications — only the caller's own sent items ──────────

    [Fact]
    public async Task GetSentNotifications_returns_only_callers_own_sent_items()
    {
        var workspace  = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var adminA  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var adminB  = MakeUser(SuperAdminRoleId, null, $"sb-{Uid()}");
        var user    = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(adminA, adminB, user);
        await db.SaveChangesAsync();

        await using var ctxA = As(adminA.Id, adminA.Email);
        var sentByA = await ctxA.Sender.Send(NotifCmd("From A", user.Id));
        Assert.True(sentByA.IsSuccess);

        await using var ctxB = As(adminB.Id, adminB.Email);
        var sentByB = await ctxB.Sender.Send(NotifCmd("From B", user.Id));
        Assert.True(sentByB.IsSuccess);

        await using var queryCtx = As(adminA.Id, adminA.Email);
        var result = await queryCtx.Sender.Send(new GetSentNotificationsQuery());

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Contains(result.Value!.Items, i => i.Id == sentByA.Value!);
        Assert.DoesNotContain(result.Value!.Items, i => i.Id == sentByB.Value!);
    }

    // ── 12. GetSentNotificationById — owner sees detail, non-owner forbidden ──

    [Fact]
    public async Task GetSentNotificationById_owner_sees_detail()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var user   = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, user);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var send = await ctx.Sender.Send(NotifCmd("Detail me", user.Id));
        Assert.True(send.IsSuccess);

        var result = await ctx.Sender.Send(new GetSentNotificationByIdQuery(send.Value!));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(send.Value!, result.Value!.Id);
    }

    [Fact]
    public async Task GetSentNotificationById_non_owner_admin_returns_forbidden()
    {
        var workspace      = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var sender      = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var user        = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");
        // Must be non-SuperAdmin (RoleLevel != 0) to exercise the ownership check.
        var workspaceAdmin = MakeUser(AdminRoleId, workspace.Id, $"ta-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(sender, user, workspaceAdmin);
        await db.SaveChangesAsync();

        await using var senderCtx = As(sender.Id, sender.Email);
        var send = await senderCtx.Sender.Send(NotifCmd("Not yours", user.Id));
        Assert.True(send.IsSuccess);

        await using var viewerCtx = As(workspaceAdmin.Id, workspaceAdmin.Email);
        var result = await viewerCtx.Sender.Send(new GetSentNotificationByIdQuery(send.Value!));

        Assert.False(result.IsSuccess);
        Assert.Equal("Notifications.NotOwner", result.Error.Code);
    }

    // ── 13. ArchiveNotification — caller can archive their own inbox item ─────

    [Fact]
    public async Task ArchiveNotification_sets_IsArchived_on_own_item()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var user   = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, user);
        await db.SaveChangesAsync();

        await using var adminCtx = As(admin.Id, admin.Email);
        var send = await adminCtx.Sender.Send(NotifCmd("Archive me", user.Id));
        Assert.True(send.IsSuccess);

        await using var userCtx = As(user.Id, user.Email);
        var inbox = await userCtx.Sender.Send(new GetNotificationsQuery(null, null));
        var row = inbox.Value!.Items.Single(i => i.NotificationId == send.Value!);

        var archiveResult = await userCtx.Sender.Send(new ArchiveNotificationCommand(row.Id));
        Assert.True(archiveResult.IsSuccess, archiveResult.Error.Message);

        await using var verify = SeedDb();
        Assert.True(verify.UserNotifications.Single(un => un.Id == row.Id).IsArchived);
    }

    [Fact]
    public async Task ArchiveNotification_foreign_user_notification_returns_not_found()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var userA  = MakeUser(UserRoleId, workspace.Id, $"ua-{Uid()}");
        var userB  = MakeUser(UserRoleId, workspace.Id, $"ub-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, userA, userB);
        await db.SaveChangesAsync();

        await using var adminCtx = As(admin.Id, admin.Email);
        var send = await adminCtx.Sender.Send(NotifCmd("For A", userA.Id));
        Assert.True(send.IsSuccess);

        await using var ctxA = As(userA.Id, userA.Email);
        var inbox = await ctxA.Sender.Send(new GetNotificationsQuery(null, null));
        var row = inbox.Value!.Items.Single(i => i.NotificationId == send.Value!);

        await using var ctxB = As(userB.Id, userB.Email);
        var result = await ctxB.Sender.Send(new ArchiveNotificationCommand(row.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Notifications.NotFound", result.Error.Code);
    }

    // ── 14. DeleteUserNotification — caller can delete their own inbox item ───

    [Fact]
    public async Task DeleteUserNotification_removes_own_item()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var user   = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, user);
        await db.SaveChangesAsync();

        await using var adminCtx = As(admin.Id, admin.Email);
        var send = await adminCtx.Sender.Send(NotifCmd("Delete me", user.Id));
        Assert.True(send.IsSuccess);

        await using var userCtx = As(user.Id, user.Email);
        var inbox = await userCtx.Sender.Send(new GetNotificationsQuery(null, null));
        var row = inbox.Value!.Items.Single(i => i.NotificationId == send.Value!);

        var deleteResult = await userCtx.Sender.Send(new DeleteUserNotificationCommand(row.Id));
        Assert.True(deleteResult.IsSuccess, deleteResult.Error.Message);

        await using var verify = SeedDb();
        Assert.Null(verify.UserNotifications.SingleOrDefault(un => un.Id == row.Id));
    }

    [Fact]
    public async Task DeleteUserNotification_foreign_user_notification_returns_not_found()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var userA  = MakeUser(UserRoleId, workspace.Id, $"ua-{Uid()}");
        var userB  = MakeUser(UserRoleId, workspace.Id, $"ub-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, userA, userB);
        await db.SaveChangesAsync();

        await using var adminCtx = As(admin.Id, admin.Email);
        var send = await adminCtx.Sender.Send(NotifCmd("For A", userA.Id));
        Assert.True(send.IsSuccess);

        await using var ctxA = As(userA.Id, userA.Email);
        var inbox = await ctxA.Sender.Send(new GetNotificationsQuery(null, null));
        var row = inbox.Value!.Items.Single(i => i.NotificationId == send.Value!);

        await using var ctxB = As(userB.Id, userB.Email);
        var result = await ctxB.Sender.Send(new DeleteUserNotificationCommand(row.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Notifications.NotFound", result.Error.Code);
    }

    // ── 15. Workspace-scoping regressions — non-SuperAdmin senders are restricted ─

    [Fact]
    public async Task Send_ByWorkspace_scoped_admin_targeting_foreign_workspace_returns_forbidden()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin   = MakeUser(AdminRoleId, workspaceA.Id, $"adm-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title: "Cross workspace", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByWorkspace, [workspaceB.Id], null),
            ScheduledAt: null, ExpiresAt: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Notifications.OutOfScope", result.Error.Code);
    }

    [Fact]
    public async Task Send_All_scope_scoped_admin_returns_forbidden()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id, $"adm-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title: "Broadcast", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.All, null, null),
            ScheduledAt: null, ExpiresAt: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Notifications.Forbidden", result.Error.Code);
    }

    [Fact]
    public async Task Send_ByUser_scoped_admin_targeting_foreign_workspace_user_returns_forbidden()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin   = MakeUser(AdminRoleId, workspaceA.Id, $"adm-{Uid()}");
        var userInB = MakeUser(UserRoleId, workspaceB.Id, $"ub-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.AddRange(admin, userInB);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title: "Cross workspace user", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByUser, null, [userInB.Id]),
            ScheduledAt: null, ExpiresAt: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Notifications.OutOfScope", result.Error.Code);
    }

    [Fact]
    public async Task Send_ByWorkspace_scoped_admin_targeting_own_workspace_succeeds()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}", Kind = WorkspaceKind.Managed };
        var admin  = MakeUser(AdminRoleId, workspace.Id, $"adm-{Uid()}");
        var user   = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title: "Own workspace", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByWorkspace, [workspace.Id], null),
            ScheduledAt: null, ExpiresAt: null));

        Assert.True(result.IsSuccess, result.Error.Message);
    }

    /// <summary>
    /// M10.4-B — a workspace admin of a workspace that is not a gym (Personal) keeps notifications.manage, but cannot send:
    /// 403 Gym.NotAGym, and nothing is stored.
    /// </summary>
    [Fact]
    public async Task Send_scoped_admin_of_a_non_gym_workspace_is_refused()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"p-{Uid()}", Kind = WorkspaceKind.Personal };
        var admin  = MakeUser(AdminRoleId, workspace.Id, $"adm-{Uid()}");
        var member = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, member);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title: "Not a gym", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByWorkspace, [workspace.Id], null),
            ScheduledAt: null, ExpiresAt: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Gym.NotAGym", result.Error.Code);

        await using var verify = SeedDb();
        Assert.DoesNotContain(verify.UserNotifications, un => un.UserId == member.Id);
    }

    /// <summary>
    /// M10.4-B — a gym admin sending to their own gym reaches its active members only: not a member of another gym and not an
    /// inactive (pending or left) member of their own.
    /// </summary>
    [Fact]
    public async Task Send_gym_admin_reaches_only_active_members_of_their_own_gym()
    {
        var gymA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}", Kind = WorkspaceKind.Managed };
        var gymB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}", Kind = WorkspaceKind.Managed };
        var admin    = MakeUser(AdminRoleId, gymA.Id, $"adm-{Uid()}");
        var active   = MakeUser(UserRoleId, gymA.Id, $"act-{Uid()}");
        var inactive = MakeUser(UserRoleId, gymA.Id, $"ina-{Uid()}");
        var other    = MakeUser(UserRoleId, gymB.Id, $"oth-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.AddRange(gymA, gymB);
        db.Users.AddRange(admin, active, inactive, other);
        db.WorkspaceMemberships.AddRange(
            new WorkspaceMembership { Id = Guid.NewGuid(), UserId = active.Id, WorkspaceId = gymA.Id, RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow },
            new WorkspaceMembership { Id = Guid.NewGuid(), UserId = inactive.Id, WorkspaceId = gymA.Id, RoleId = UserRoleId, IsActive = false, JoinedAt = DateTimeOffset.UtcNow },
            new WorkspaceMembership { Id = Guid.NewGuid(), UserId = other.Id, WorkspaceId = gymB.Id, RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title: "Gym news", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByWorkspace, [gymA.Id], null),
            ScheduledAt: null, ExpiresAt: null));

        Assert.True(result.IsSuccess, result.Error.Message);

        await using var verify = SeedDb();
        var rows = verify.UserNotifications.Where(un => un.NotificationId == result.Value!).ToList();
        Assert.Contains(rows, r => r.UserId == active.Id);
        Assert.DoesNotContain(rows, r => r.UserId == inactive.Id);
        Assert.DoesNotContain(rows, r => r.UserId == other.Id);
    }

    /// <summary>
    /// Spec bug 2 regression — a ByWorkspace notification must reach an active member of the
    /// targeted workspace even when that member is currently SWITCHED into a different
    /// workspace. Recipients come from active memberships, not the user's current seat.
    /// </summary>
    [Fact]
    public async Task Send_ByWorkspace_reaches_member_sitting_in_another_workspace()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin   = MakeUser(SuperAdminRoleId, null, $"sa-{Uid()}");
        var member  = MakeUser(UserRoleId, workspaceB.Id, $"mb-{Uid()}"); // lands in B on login

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.AddRange(admin, member);
        // Member of BOTH workspaces; currently seated in B (LastWorkspaceId = B)
        db.WorkspaceMemberships.AddRange(
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = workspaceA.Id,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            },
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = workspaceB.Id,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        await db.SaveChangesAsync();

        await using var fix = SeedDb();
        var row = await fix.Users.FindAsync(member.Id);
        row!.LastWorkspaceId = workspaceB.Id;
        await fix.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title: "Workspace A ping", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByWorkspace, [workspaceA.Id], null),
            ScheduledAt: null, ExpiresAt: null));

        Assert.True(result.IsSuccess);

        await using var verify = SeedDb();
        var rows = verify.UserNotifications.Where(un => un.NotificationId == result.Value!).ToList();
        Assert.Contains(rows, r => r.UserId == member.Id);
    }

    /// <summary>
    /// A non-platform sender CAN send ByUser to active members of their own current
    /// workspace — the allowed targeting path for workspace admins.
    /// </summary>
    [Fact]
    public async Task Send_ByUser_scoped_admin_targeting_own_member_succeeds()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"t-{Uid()}", Kind = WorkspaceKind.Managed };
        var admin  = MakeUser(AdminRoleId, workspace.Id, $"adm-{Uid()}");
        var member = MakeUser(UserRoleId, workspace.Id, $"u-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, member);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new SendNotificationCommand(
            Title: "Member ping", Body: "Body", Type: NotificationType.Info,
            Icon: null, Link: null, Metadata: null, Channels: NotificationChannel.Internal,
            Targeting: new NotificationTargeting(TargetScope.ByUser, null, [member.Id]),
            ScheduledAt: null, ExpiresAt: null));

        Assert.True(result.IsSuccess, result.Error.Message);

        await using var verify = SeedDb();
        var rows = verify.UserNotifications.Where(un => un.NotificationId == result.Value!).ToList();
        Assert.Contains(rows, r => r.UserId == member.Id);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static SendNotificationCommand NotifCmd(string title, Guid targetUserId) =>
        new(title, "Test body", NotificationType.Info,
            null, null, null, NotificationChannel.Internal,
            new NotificationTargeting(TargetScope.ByUser, null, [targetUserId]),
            null, null);

    private static User MakeUser(Guid roleId, Guid? workspaceId, string localPart)
    {
        var id = Guid.NewGuid();
        return new User
        {
            Id           = id,
            Email        = $"{localPart}@test.local",
            FirstName    = localPart,
            PasswordHash = "x",
            IsPlatformAdmin = roleId == SuperAdminRoleId,
            LastWorkspaceId = workspaceId,
            IsActive     = true,
            Mfa          = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id }
        };
    }
}
