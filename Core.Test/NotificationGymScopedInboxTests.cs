using Core.Application;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Application.Features.Notifications.Commands.MarkAllNotificationsRead;
using Core.Application.Features.Notifications.Commands.MarkNotificationRead;
using Core.Application.Features.Notifications.Queries.GetNotifications;
using Core.Application.Features.Notifications.Queries.GetUnreadCount;
using Core.Domain.Identity;
using Core.Domain.Notifications;
using Core.Test.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Core.Test;

/// <summary>
/// M10.7-B: the inbox, the unread count and read-all follow the session gym, plus notifications that belong to no gym.
/// </summary>
[Collection("Integration")]
public sealed class NotificationGymScopedInboxTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private sealed record Seeded(Guid UserId, string Email, Guid GymA, Guid GymB, Guid InA, Guid InB, Guid NoGym);

    private async Task<Seeded> SeedAsync()
    {
        var gymA = new Workspace { Id = Guid.NewGuid(), Name = $"a-{Uid()}" };
        var gymB = new Workspace { Id = Guid.NewGuid(), Name = $"b-{Uid()}" };
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"m-{Uid()}@test.local", FirstName = "m", PasswordHash = "x", IsActive = true,
            LastWorkspaceId = gymA.Id, Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id }
        };

        await using var db = SeedDb();
        db.Workspaces.AddRange(gymA, gymB);
        db.Users.Add(user);
        foreach (var gym in new[] { gymA, gymB })
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow
            });

        var inA = AddNotification(db, id, gymA.Id, "A");
        var inB = AddNotification(db, id, gymB.Id, "B");
        var noGym = AddNotification(db, id, null, "none");
        await db.SaveChangesAsync();
        return new Seeded(id, user.Email, gymA.Id, gymB.Id, inA, inB, noGym);
    }

    private static Guid AddNotification(Core.Infrastructure.Persistence.CoreDbContext db, Guid userId, Guid? workspaceId, string title)
    {
        var n = new Notification
        {
            Id = Guid.NewGuid(), Title = title, Body = "b", Type = NotificationType.Info, WorkspaceId = workspaceId,
            Channels = NotificationChannel.Internal, TargetScope = TargetScope.All, CreatedByUserId = userId, SentAt = DateTimeOffset.UtcNow
        };
        db.Notifications.Add(n);
        db.UserNotifications.Add(new UserNotification
        {
            Id = Guid.NewGuid(), NotificationId = n.Id, UserId = userId, WorkspaceId = workspaceId, DeliveredAt = DateTimeOffset.UtcNow
        });
        return n.Id;
    }

    /// <summary>In gym A the list, its total and its unread count hold A's notification and the one with no gym, not B's.</summary>
    [Fact]
    public async Task Inbox_shows_the_session_gym_and_notifications_with_no_gym()
    {
        var s = await SeedAsync();
        await using var ctx = As(s.UserId, s.Email, workspaceId: s.GymA);

        var page = (await ctx.Sender.Send(new GetNotificationsQuery(null, null))).Value!;

        Assert.Equal(new[] { s.InA, s.NoGym }.Order(), page.Items.Select(i => i.NotificationId).Order());
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.UnreadCount);
    }

    /// <summary>The unread-count route gives the same number as the list.</summary>
    [Fact]
    public async Task Unread_count_follows_the_session_gym()
    {
        var s = await SeedAsync();
        await using var ctx = As(s.UserId, s.Email, workspaceId: s.GymA);

        var count = await ctx.Sender.Send(new GetUnreadCountQuery());

        Assert.Equal(2, count.Value);
    }

    /// <summary>Read-all in gym A leaves gym B's notification unread.</summary>
    [Fact]
    public async Task Read_all_leaves_another_gyms_notification_unread()
    {
        var s = await SeedAsync();
        await using (var ctx = As(s.UserId, s.Email, workspaceId: s.GymA))
            Assert.True((await ctx.Sender.Send(new MarkAllNotificationsReadCommand())).IsSuccess);

        await using var verify = SeedDb();
        var rows = verify.UserNotifications.Where(u => u.UserId == s.UserId).ToList();
        Assert.True(rows.Single(u => u.NotificationId == s.InA).IsRead);
        Assert.True(rows.Single(u => u.NotificationId == s.NoGym).IsRead);
        Assert.False(rows.Single(u => u.NotificationId == s.InB).IsRead);
    }

    /// <summary>After a switch to gym B the list shows B's notification and the one with no gym, not A's.</summary>
    [Fact]
    public async Task Inbox_follows_a_switch_to_the_other_gym()
    {
        var s = await SeedAsync();
        await using var ctx = As(s.UserId, s.Email, workspaceId: s.GymB);

        var page = (await ctx.Sender.Send(new GetNotificationsQuery(null, null))).Value!;

        Assert.Equal(new[] { s.InB, s.NoGym }.Order(), page.Items.Select(i => i.NotificationId).Order());
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.UnreadCount);
    }

    /// <summary>After mark-read in gym A the count (the value pushed to the member) is gym A's remaining unread, not gym B's.</summary>
    [Fact]
    public async Task Count_after_mark_read_follows_the_session_gym()
    {
        var s = await SeedAsync();
        await using var ctx = As(s.UserId, s.Email, workspaceId: s.GymA);
        Guid userNotificationId;
        await using (var db = SeedDb())
            userNotificationId = db.UserNotifications.Single(u => u.UserId == s.UserId && u.NotificationId == s.InA).Id;

        Assert.True((await ctx.Sender.Send(new MarkNotificationReadCommand(userNotificationId))).IsSuccess);

        Assert.Equal(1, (await ctx.Sender.Send(new GetUnreadCountQuery())).Value);
    }

    /// <summary>A person rejected by gym B (no longer a member there) still reads the rejection from gym A, because a join decision is stored without a gym.</summary>
    [Fact]
    public async Task A_rejected_person_reads_the_rejection_from_another_gym()
    {
        var s = await SeedAsync();
        await using (var db = SeedDb())
        {
            var m = db.WorkspaceMemberships.Single(x => x.UserId == s.UserId && x.WorkspaceId == s.GymB);
            m.IsActive = false;
            m.Status = MembershipStatus.Rejected;
            await db.SaveChangesAsync();
        }

        await using var ctx = As(s.UserId, s.Email, workspaceId: s.GymA);
        await new GymNotifier(ctx.Get<IGymRepository>(), ctx.Get<INotificationRepository>(), ctx.Get<INotificationPusher>(),
                ctx.Get<IPushDeliveryService>(), NullLogger<GymNotifier>.Instance)
            .NotifyAsync(new GymNotification(s.GymB, [s.UserId], NotificationType.Info, "Request declined", "Not now.",
                IncludeInactiveMembers: true));

        var page = (await ctx.Sender.Send(new GetNotificationsQuery(null, null))).Value!;
        Assert.Contains(page.Items, i => i.Title == "Request declined");
    }
}
