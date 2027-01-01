using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Core.Domain.Common;
using Core.Domain.Notifications;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>
/// Small helpers shared by the two halves of demo seed B that belong to #237 (members' activity and partnerships): a stable
/// hash for "random" choices that must not change between runs, a way to add only the rows that are missing, and the
/// notification rows both halves write.
/// </summary>
internal static class DemoSeedBSupport
{
    public const string Author = "DemoSeed";

    /// <summary>A number made from a name, the same on every run and machine (the first 4 bytes of its SHA-256).</summary>
    public static uint Hash(string name) => BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes("gymapp-demo-b:" + name)), 0);

    /// <summary>Adds the rows whose id is not stored yet and returns how many were new and how many were already there.</summary>
    public static async Task<(int Created, int Existing)> AddMissingAsync<T>(
        CoreDbContext db, IEnumerable<T> rows, CancellationToken cancellationToken) where T : Entity
    {
        var list = rows.GroupBy(r => r.Id).Select(g => g.First()).ToList();
        var ids = list.Select(r => r.Id).ToList();
        var present = (await db.Set<T>().IgnoreQueryFilters().Where(r => ids.Contains(r.Id)).Select(r => r.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        var missing = list.Where(r => !present.Contains(r.Id)).ToList();
        db.Set<T>().AddRange(missing);
        return (missing.Count, present.Count);
    }

    /// <summary>
    /// One in-app notification for one member of the gym, with stable ids made from <paramref name="key"/>. The member
    /// sees it as read when <paramref name="read"/> is set.
    /// </summary>
    public static (Notification Notice, UserNotification Recipient) Notice(
        Guid gymId, Guid createdBy, Guid userId, string key, NotificationType type, string title, string body,
        string? entityType, Guid? entityId, DateTimeOffset sentAt, bool read, TargetScope scope = TargetScope.ByUser)
    {
        var id = DemoIds.For($"notification:forge:{key}");
        var notice = new Notification
        {
            Id = id, Title = title, Body = body, Type = type, Channels = NotificationChannel.Internal, TargetScope = scope,
            EntityType = entityType, EntityId = entityId, SentAt = sentAt, WorkspaceId = gymId, CreatedByUserId = createdBy,
            CreatedBy = Author,
        };
        var recipient = new UserNotification
        {
            Id = DemoIds.For($"usernotification:forge:{key}:{userId}"), NotificationId = id, WorkspaceId = gymId, UserId = userId,
            DeliveredAt = sentAt, IsRead = read, ReadAt = read ? sentAt.AddHours(3) : null,
        };
        return (notice, recipient);
    }
}
