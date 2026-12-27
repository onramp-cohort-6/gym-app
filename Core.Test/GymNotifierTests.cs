using Microsoft.EntityFrameworkCore;
using Core.Application;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Notifications;
using Core.Test.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Core.Test;

/// <summary>M10.1-B: the one service gym features call to notify members. In-app rows and push follow each member's two switches in that gym.</summary>
[Collection("Integration")]
public sealed class GymNotifierTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gn-{Uid()}", TimeZone = "Asia/Beirut" };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<(User User, string Token)> SeedMemberAsync(
        Workspace gym, bool push = true, bool inApp = true, bool active = true, bool withProfile = true, MembershipStatus? status = null)
    {
        var id = Guid.NewGuid();
        var token = $"fcm-{Uid()}";
        var user = new User
        {
            Id = id, Email = $"gn-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = UserRoleId, IsActive = active,
            Status = status ?? (active ? MembershipStatus.Active : MembershipStatus.Left), JoinedAt = DateTimeOffset.UtcNow,
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(membership);
        db.PushDevices.Add(new PushDevice { Id = Guid.NewGuid(), UserId = id, Token = token, Platform = "android", LastSeenAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        if (withProfile)
        {
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO \"MemberProfiles\" (\"WorkspaceMembershipId\", \"WorkspaceId\", \"LookingForPartner\", \"ShowOnLeaderboard\", \"PushEnabled\", \"InAppEnabled\") VALUES ({0}, {1}, false, true, {2}, {3})",
                membership.Id, gym.Id, push, inApp);
        }

        return (user, token);
    }

    /// <summary>The real notifier: the test base replaces <see cref="IGymNotifier"/> with a capturing fake for other features' tests.</summary>
    private static GymNotifier Notifier(TestContext ctx) => new(
        ctx.Get<IGymRepository>(), ctx.Get<INotificationRepository>(), ctx.Get<INotificationPusher>(),
        ctx.Get<IPushDeliveryService>(), NullLogger<GymNotifier>.Instance);

    private async Task<int> InAppRowsAsync(User user)
    {
        await using var db = SeedDb();
        return await db.Set<UserNotification>().CountAsync(n => n.UserId == user.Id);
    }

    private async Task<List<string>> NotifyAsync(
        Workspace gym, GymNotificationKind kind, string? entityType = null, Guid? entityId = null, params User[] users)
    {
        await using var ctx = As(users[0].Id, users[0].Email!, workspaceId: gym.Id);
        await Notifier(ctx).NotifyAsync(new GymNotification(
            gym.Id, users.Select(u => u.Id).ToList(), NotificationType.Info, "Booking approved", "See you at 18:00.", entityType, entityId, kind));
        return ctx.Get<CapturingPushNotificationSender>().Attempted.ToList();
    }

    /// <summary>AddApplication registers the real notifier for features to inject.</summary>
    [Fact]
    public void Is_registered_by_AddApplication()
    {
        var descriptor = Assert.Single(new ServiceCollection().AddApplication(), d => d.ServiceType == typeof(IGymNotifier));
        Assert.Equal(typeof(GymNotifier), descriptor.ImplementationType);
    }

    /// <summary>With both switches on (and for a member with no profile row) the member gets the in-app row and the push.</summary>
    [Fact]
    public async Task Both_switches_on_gives_in_app_and_push()
    {
        var gym = await SeedGymAsync();
        var (withProfile, tokenA) = await SeedMemberAsync(gym);
        var (noProfile, tokenB) = await SeedMemberAsync(gym, withProfile: false);

        var pushed = await NotifyAsync(gym, GymNotificationKind.Other, users: [withProfile, noProfile]);

        Assert.Equal(1, await InAppRowsAsync(withProfile));
        Assert.Equal(1, await InAppRowsAsync(noProfile));
        Assert.Contains(tokenA, pushed);
        Assert.Contains(tokenB, pushed);
    }

    /// <summary>Push off: no push for that member, but the in-app row is still added.</summary>
    [Fact]
    public async Task Push_off_means_no_push_but_the_list_still_gets_it()
    {
        var gym = await SeedGymAsync();
        var (quiet, quietToken) = await SeedMemberAsync(gym, push: false);
        var (loud, loudToken) = await SeedMemberAsync(gym);

        var pushed = await NotifyAsync(gym, GymNotificationKind.Other, users: [quiet, loud]);

        Assert.Equal(1, await InAppRowsAsync(quiet));
        Assert.DoesNotContain(quietToken, pushed);
        Assert.Contains(loudToken, pushed);
    }

    /// <summary>In-app off hides likes, comments, new posts, badges and challenge results, but nothing else; the push is not affected.</summary>
    [Theory]
    [InlineData(GymNotificationKind.Like, 0)]
    [InlineData(GymNotificationKind.Comment, 0)]
    [InlineData(GymNotificationKind.NewPost, 0)]
    [InlineData(GymNotificationKind.Badge, 0)]
    [InlineData(GymNotificationKind.ChallengeResult, 0)]
    [InlineData(GymNotificationKind.Other, 1)]
    public async Task In_app_off_hides_only_the_switchable_kinds(GymNotificationKind kind, int expectedRows)
    {
        var gym = await SeedGymAsync();
        var (member, token) = await SeedMemberAsync(gym, inApp: false);

        var pushed = await NotifyAsync(gym, kind, users: [member]);

        Assert.Equal(expectedRows, await InAppRowsAsync(member));
        Assert.Contains(token, pushed);
    }

    /// <summary>Someone who left, someone from another gym and an unknown id are skipped; the notification belongs to the gym.</summary>
    [Fact]
    public async Task Only_active_members_of_the_gym_are_notified()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var (member, memberToken) = await SeedMemberAsync(gym);
        var (left, leftToken) = await SeedMemberAsync(gym, active: false);
        var (elsewhere, elsewhereToken) = await SeedMemberAsync(otherGym);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        await Notifier(ctx).NotifyAsync(new GymNotification(
            gym.Id, [member.Id, left.Id, elsewhere.Id, Guid.NewGuid()], NotificationType.Info, "Hello", "Body"));

        Assert.Equal(0, await InAppRowsAsync(left));
        Assert.Equal(0, await InAppRowsAsync(elsewhere));
        var pushed = ctx.Get<CapturingPushNotificationSender>().Attempted;
        Assert.Equal([memberToken], pushed);
        Assert.DoesNotContain(leftToken, pushed);
        Assert.DoesNotContain(elsewhereToken, pushed);
        await using var db = SeedDb();
        var row = await db.Set<UserNotification>().SingleAsync(n => n.UserId == member.Id);
        Assert.Equal(gym.Id, row.WorkspaceId);
    }

    /// <summary>The entity the notification opens is stored and returned by the inbox query, so a tap goes to the right screen.</summary>
    [Fact]
    public async Task Entity_type_and_id_are_stored_and_returned_by_the_inbox()
    {
        var gym = await SeedGymAsync();
        var (member, _) = await SeedMemberAsync(gym);
        var bookingId = Guid.NewGuid();

        await NotifyAsync(gym, GymNotificationKind.Other, "Booking", bookingId, member);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var inbox = await ctx.Sender.Send(new Core.Application.Features.Notifications.Queries.GetNotifications.GetNotificationsQuery(null, null));
        Assert.True(inbox.IsSuccess);
        var item = Assert.Single(inbox.Value!.Items);
        Assert.Equal(("Booking", bookingId), (item.EntityType, item.EntityId));
    }

    /// <summary>A person whose join request was rejected has an inactive membership row: they are told only when the notice opts in, and a stranger with no row is still skipped.</summary>
    [Fact]
    public async Task A_rejected_person_is_told_only_when_the_notice_opts_in()
    {
        var gym = await SeedGymAsync();
        var (staff, _) = await SeedMemberAsync(gym);
        var (rejected, rejectedToken) = await SeedMemberAsync(gym, active: false, withProfile: false, status: MembershipStatus.Rejected);
        var stranger = (await SeedMemberAsync(await SeedGymAsync())).User;

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var notifier = Notifier(ctx);
        await notifier.NotifyAsync(new GymNotification(gym.Id, [rejected.Id], NotificationType.Info, "Join request update", "No."));
        Assert.Equal(0, await InAppRowsAsync(rejected));

        await notifier.NotifyAsync(new GymNotification(gym.Id, [rejected.Id, stranger.Id], NotificationType.Info, "Join request update", "No.",
            "Gym", gym.Id, IncludeInactiveMembers: true));

        Assert.Equal(1, await InAppRowsAsync(rejected));
        Assert.Equal(0, await InAppRowsAsync(stranger));
        Assert.Contains(rejectedToken, ctx.Get<CapturingPushNotificationSender>().Attempted);
    }

    /// <summary>Members are still told when the caller's request token is already cancelled: the change was saved.</summary>
    [Fact]
    public async Task A_cancelled_request_token_does_not_stop_the_notice()
    {
        var gym = await SeedGymAsync();
        var (member, token) = await SeedMemberAsync(gym);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        await Notifier(ctx).NotifyAsync(
            new GymNotification(gym.Id, [member.Id], NotificationType.Info, "Class cancelled", "See you next week."), cts.Token);

        Assert.Equal(1, await InAppRowsAsync(member));
        Assert.Contains(token, ctx.Get<CapturingPushNotificationSender>().Attempted);
    }

    /// <summary>A live event or push that fails is logged and never thrown, and the in-app row stays.</summary>
    [Fact]
    public async Task A_failing_live_event_or_push_is_logged_not_thrown()
    {
        var gym = await SeedGymAsync();
        var (member, _) = await SeedMemberAsync(gym);
        var logger = new CapturingLogger();

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var notifier = new GymNotifier(
            ctx.Get<IGymRepository>(), ctx.Get<INotificationRepository>(), new ThrowingPusher(), new ThrowingPush(), logger);
        await notifier.NotifyAsync(new GymNotification(gym.Id, [member.Id], NotificationType.Info, "Hello", "Body"));

        Assert.Equal(1, await InAppRowsAsync(member));
        Assert.Equal(2, logger.Errors);
    }

    private sealed class CapturingLogger : Microsoft.Extensions.Logging.ILogger<GymNotifier>
    {
        public int Errors { get; private set; }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;
        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, Microsoft.Extensions.Logging.EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == Microsoft.Extensions.Logging.LogLevel.Error) Errors++;
        }
    }

    private sealed class ThrowingPusher : INotificationPusher
    {
        public Task PushNewNotificationAsync(Guid userId, Core.Application.Common.Models.NotificationPushDto dto, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("hub down");
        public Task PushUnreadCountAsync(Guid userId, int count, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task PushDeletedAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class ThrowingPush : IPushDeliveryService
    {
        public Task<PushDeliveryResult> SendToUserAsync(Guid userId, string title, string body, Guid? deviceId = null, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("provider down");
    }

    /// <summary>Nobody to tell: nothing is written and nothing fails.</summary>
    [Fact]
    public async Task Empty_recipient_list_does_nothing()
    {
        var gym = await SeedGymAsync();
        var (member, _) = await SeedMemberAsync(gym);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        await Notifier(ctx).NotifyAsync(new GymNotification(gym.Id, [], NotificationType.Info, "Hello", "Body"));

        Assert.Equal(0, await InAppRowsAsync(member));
        Assert.Empty(ctx.Get<CapturingPushNotificationSender>().Attempted);
    }
}
