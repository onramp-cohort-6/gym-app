using Core.Domain.Common;

namespace Core.Domain.Notifications;

public sealed class NotificationRecipient : Entity
{
    public Guid NotificationId { get; set; }
    public RecipientType RecipientType { get; set; }
    public Guid RecipientId { get; set; }

    public Notification Notification { get; set; } = null!;
}
