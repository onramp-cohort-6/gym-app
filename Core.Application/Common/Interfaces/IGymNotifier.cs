using Core.Domain.Notifications;

namespace Core.Application.Common.Interfaces;

/// <summary>
/// What a gym notification is about. The first five are the "switchable" ones: a member who turned <c>InAppEnabled</c> off does
/// not get them in the in-app list (ER v4.2). Every other kind is always added to the list.
/// </summary>
public enum GymNotificationKind
{
    Other = 0,
    Like = 1,
    Comment = 2,
    NewPost = 3,
    Badge = 4,
    ChallengeResult = 5,
}

/// <summary>
/// One notice for members of one gym. <paramref name="EntityType"/> and <paramref name="EntityId"/> say what opens when it is tapped.
/// <paramref name="Kind"/> decides whether a member's in-app switch hides it. Users who are not active members of the gym are skipped,
/// unless <paramref name="IncludeInactiveMembers"/> is set: then anyone with a membership row in that gym is told (a join decision
/// reaches the person whose request was rejected). Set it only for notices about the person's own membership.
/// </summary>
public sealed record GymNotification(
    Guid WorkspaceId, IReadOnlyCollection<Guid> UserIds, NotificationType Type, string Title, string Body,
    string? EntityType = null, Guid? EntityId = null, GymNotificationKind Kind = GymNotificationKind.Other, bool IncludeInactiveMembers = false);

/// <summary>
/// The one service every gym feature calls to tell members something (a booking was approved, a badge was earned, a challenge
/// ended). It writes the in-app notification and sends the push, and respects each member's two switches for that gym:
/// <c>PushEnabled</c> off means no push at all, <c>InAppEnabled</c> off hides only the switchable kinds. Call it after your own save
/// succeeded. Provider failures are logged, never thrown.
/// </summary>
public interface IGymNotifier
{
    Task NotifyAsync(GymNotification notification, CancellationToken cancellationToken = default);
}
