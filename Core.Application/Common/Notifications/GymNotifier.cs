using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Models;
using Core.Domain.Notifications;

namespace Core.Application.Common.Notifications;

/// <summary><see cref="IGymNotifier"/>: one in-app notification row per recipient, the live SignalR event, and the push.</summary>
public sealed class GymNotifier(
    IGymRepository gymRepository,
    INotificationRepository notificationRepository,
    INotificationPusher notificationPusher,
    IPushDeliveryService pushDelivery,
    ILogger<GymNotifier> logger) : IGymNotifier
{
    /// <summary>Kinds a member can hide from the in-app list with the in-app switch.</summary>
    private static readonly HashSet<GymNotificationKind> Switchable =
    [
        GymNotificationKind.Like, GymNotificationKind.Comment, GymNotificationKind.NewPost,
        GymNotificationKind.Badge, GymNotificationKind.ChallengeResult,
    ];

    public async Task NotifyAsync(GymNotification notification, CancellationToken cancellationToken = default)
    {
        var wanted = notification.UserIds.Distinct().ToList();
        if (wanted.Count == 0)
            return;

        // The caller's change is already saved: the request's token is not used here, so a dropped connection or a timeout
        // cannot leave members untold (a retry would answer "already done" and never send again).
        var ct = CancellationToken.None;
        var switches = await gymRepository.GetNotificationSwitchesAsync(notification.WorkspaceId, wanted, notification.IncludeInactiveMembers, ct);
        var inAppUsers = switches
            .Where(s => s.Value.InAppEnabled || !Switchable.Contains(notification.Kind))
            .Select(s => s.Key).ToList();
        var pushUsers = switches.Where(s => s.Value.PushEnabled).Select(s => s.Key).ToList();

        // A notice for people who may not be active members (a join decision, also a rejection) is stored without a gym:
        // the inbox shows the session gym plus notices with no gym, and a rejected person can never switch into that gym.
        Guid? storedWorkspaceId = notification.IncludeInactiveMembers ? null : notification.WorkspaceId;

        var now = DateTimeOffset.UtcNow;
        if (inAppUsers.Count > 0)
        {
            var row = new Notification
            {
                Id = Guid.NewGuid(),
                Title = notification.Title,
                Body = notification.Body,
                Type = notification.Type,
                EntityType = notification.EntityType,
                EntityId = notification.EntityId,
                Channels = NotificationChannel.Internal,
                TargetScope = TargetScope.ByUser,
                SentAt = now,
                CreatedByUserId = Guid.Empty,
                WorkspaceId = storedWorkspaceId,
            };
            notificationRepository.Add(row);
            var userRows = inAppUsers.Select(userId => new UserNotification
            {
                Id = Guid.NewGuid(), NotificationId = row.Id, WorkspaceId = storedWorkspaceId, UserId = userId, DeliveredAt = now,
            }).ToList();
            notificationRepository.AddUserNotifications(userRows);
            await notificationRepository.SaveChangesAsync(ct);

            foreach (var userRow in userRows)
            {
                var dto = new NotificationPushDto(userRow.Id, row.Id, row.Title, row.Body, row.Type, null, null, null, now);
                await TryAsync(() => notificationPusher.PushNewNotificationAsync(userRow.UserId, dto, ct), "live event", userRow.UserId);
            }
        }

        foreach (var userId in pushUsers)
            await TryAsync(() => pushDelivery.SendToUserAsync(userId, notification.Title, notification.Body, null, ct), "push", userId);
    }

    private async Task TryAsync(Func<Task> action, string what, Guid userId)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Sending the {What} to member {UserId} failed", what, userId);
        }
    }
}
