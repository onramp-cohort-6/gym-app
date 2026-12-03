using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Notifications;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository(CoreDbContext dbContext, ILogger<NotificationRepository> logger) : INotificationRepository
{
    public void Add(Notification notification)
    {
        try
        {
            dbContext.Notifications.Add(notification);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. NotificationId={NotificationId}", nameof(NotificationRepository), nameof(Add), notification.Id);
            throw;
        }
    }

    public void AddRecipients(IEnumerable<NotificationRecipient> recipients)
    {
        try
        {
            dbContext.NotificationRecipients.AddRange(recipients);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(NotificationRepository), nameof(AddRecipients));
            throw;
        }
    }

    public void AddUserNotifications(IEnumerable<UserNotification> userNotifications)
    {
        try
        {
            dbContext.UserNotifications.AddRange(userNotifications);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(NotificationRepository), nameof(AddUserNotifications));
            throw;
        }
    }

    public void AddOutboxMessages(IEnumerable<NotificationOutboxMessage> messages)
    {
        try
        {
            dbContext.NotificationOutboxMessages.AddRange(messages);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(NotificationRepository), nameof(AddOutboxMessages));
            throw;
        }
    }

    public async Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Notifications.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Id={Id}", nameof(NotificationRepository), nameof(GetByIdAsync), id);
            throw;
        }
    }

    public async Task<UserNotification?> GetUserNotificationAsync(
        Guid userNotificationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.UserNotifications
                .FirstOrDefaultAsync(un => un.Id == userNotificationId && un.UserId == userId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserNotificationId={UserNotificationId}, UserId={UserId}", nameof(NotificationRepository), nameof(GetUserNotificationAsync), userNotificationId, userId);
            throw;
        }
    }

    public async Task<List<Guid>> GetRecipientUserIdsAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.UserNotifications
                .Where(un => un.NotificationId == notificationId)
                .Select(un => un.UserId)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. NotificationId={NotificationId}", nameof(NotificationRepository), nameof(GetRecipientUserIdsAsync), notificationId);
            throw;
        }
    }

    public void Remove(UserNotification userNotification)
    {
        try
        {
            dbContext.UserNotifications.Remove(userNotification);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserNotificationId={UserNotificationId}", nameof(NotificationRepository), nameof(Remove), userNotification.Id);
            throw;
        }
    }

    public async Task MarkAllReadAsync(Guid userId, DateTimeOffset readAt, CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.UserNotifications
                .Where(un => un.UserId == userId && !un.IsRead && !un.IsArchived)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(un => un.IsRead, true)
                    .SetProperty(un => un.ReadAt, readAt),
                    cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}, ReadAt={ReadAt}", nameof(NotificationRepository), nameof(MarkAllReadAsync), userId, readAt);
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(NotificationRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
