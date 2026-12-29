using Core.Application.Common.Paging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Notifications.Queries.GetNotifications;
using Core.Application.Features.Notifications.Queries.GetSentNotificationById;
using Core.Application.Features.Notifications.Queries.GetSentNotifications;
using Core.Domain.Notifications;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class NotificationQueryRepository(CoreDbContext dbContext, ILogger<NotificationQueryRepository> logger) : INotificationQueryRepository
{
    public async Task<(List<NotificationInboxRow> Items, int TotalCount, int UnreadCount)> GetInboxAsync(
        Guid userId,
        Guid workspaceId,
        InboxFilter filter,
        NotificationType? type,
        int page,
        int pageSize,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var baseQuery = dbContext.UserNotifications
                .AsNoTracking()
                .Where(un => un.UserId == userId
                    && (un.WorkspaceId == null || un.WorkspaceId == workspaceId)
                    && !un.Notification.IsDeleted
                    && (un.Notification.ExpiresAt == null || un.Notification.ExpiresAt > now));

            baseQuery = filter switch
            {
                InboxFilter.Unread   => baseQuery.Where(un => !un.IsRead && !un.IsArchived),
                InboxFilter.Archived => baseQuery.Where(un => un.IsArchived),
                _                    => baseQuery.Where(un => !un.IsArchived)
            };

            if (type.HasValue)
                baseQuery = baseQuery.Where(un => un.Notification.Type == type.Value);

            var totalCount = await baseQuery.CountAsync(cancellationToken);

            var unreadCount = await dbContext.UserNotifications
                .AsNoTracking()
                .Where(un => un.UserId == userId
                    && (un.WorkspaceId == null || un.WorkspaceId == workspaceId)
                    && !un.IsRead
                    && !un.IsArchived
                    && !un.Notification.IsDeleted
                    && (un.Notification.ExpiresAt == null || un.Notification.ExpiresAt > now))
                .CountAsync(cancellationToken);

            var items = await baseQuery
                .OrderByDescending(un => un.DeliveredAt)
                .Skip(PageRequest.SkipFor(page, pageSize))
                .Take(pageSize)
                .Select(un => new NotificationInboxRow(
                    un.Id,
                    un.NotificationId,
                    un.Notification.Title,
                    un.Notification.Body,
                    un.Notification.Type,
                    un.Notification.Icon,
                    un.Notification.Link,
                    un.Notification.Metadata,
                    un.IsRead,
                    un.ReadAt,
                    un.IsArchived,
                    un.DeliveredAt,
                    un.Notification.ExpiresAt,
                    un.Notification.EntityType,
                    un.Notification.EntityId))
                .ToListAsync(cancellationToken);

            return (items, totalCount, unreadCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}, Filter={Filter}, Type={Type}, Page={Page}, PageSize={PageSize}", nameof(NotificationQueryRepository), nameof(GetInboxAsync), userId, filter, type, page, pageSize);
            throw;
        }
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;
            return await dbContext.UserNotifications
                .AsNoTracking()
                .Where(un => un.UserId == userId
                    && (un.WorkspaceId == null || un.WorkspaceId == workspaceId)
                    && !un.IsRead
                    && !un.IsArchived
                    && !un.Notification.IsDeleted
                    && (un.Notification.ExpiresAt == null || un.Notification.ExpiresAt > now))
                .CountAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(NotificationQueryRepository), nameof(GetUnreadCountAsync), userId);
            throw;
        }
    }

    public async Task<(List<SentNotificationRow> Items, int TotalCount)> GetSentAsync(
        Guid createdByUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = dbContext.Notifications
                .AsNoTracking()
                .Where(n => n.CreatedByUserId == createdByUserId && !n.IsDeleted);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(n => n.CreatedAt)
                .Skip(PageRequest.SkipFor(page, pageSize))
                .Take(pageSize)
                .Select(n => new SentNotificationRow(
                    n.Id,
                    n.Title,
                    n.Body,
                    n.Type,
                    n.Channels,
                    n.TargetScope,
                    n.UserNotifications.Count,
                    n.UserNotifications.Count(un => un.IsRead),
                    n.SentAt,
                    n.CreatedAt,
                    n.ExpiresAt))
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. CreatedByUserId={CreatedByUserId}, Page={Page}, PageSize={PageSize}", nameof(NotificationQueryRepository), nameof(GetSentAsync), createdByUserId, page, pageSize);
            throw;
        }
    }

    public async Task<SentNotificationDetailResponse?> GetSentByIdAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Notifications
                .AsNoTracking()
                .Where(n => n.Id == notificationId && !n.IsDeleted)
                .Select(n => new SentNotificationDetailResponse(
                    n.Id,
                    n.Title,
                    n.Body,
                    n.Type,
                    n.Icon,
                    n.Link,
                    n.Metadata,
                    n.Channels,
                    n.TargetScope,
                    n.ScheduledAt,
                    n.ExpiresAt,
                    n.SentAt,
                    n.CreatedAt,
                    n.UserNotifications.Count,
                    n.UserNotifications.Count(un => un.IsRead),
                    n.UserNotifications.Count(un => !un.IsRead),
                    n.UserNotifications.Count(un => un.IsArchived)))
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. NotificationId={NotificationId}", nameof(NotificationQueryRepository), nameof(GetSentByIdAsync), notificationId);
            throw;
        }
    }
}
