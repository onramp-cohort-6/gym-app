using Core.Application.Features.Points.Contracts;

namespace Core.Application.Features.Gyms.Contracts;

/// <summary>
/// Another member's profile in the session gym. <see cref="ConversationId"/> is set only for partners.
/// </summary>
public sealed record MemberProfileDto(
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    string? Bio,
    string? Goals,
    ExperienceLevel? ExperienceLevel,
    IReadOnlyList<PreferredTimeSlot> PreferredTimes,
    bool LookingForPartner,
    LevelDto Level,
    IReadOnlyList<EarnedBadgeDto> Badges,
    bool IsPartner,
    Guid? ConversationId);

/// <summary>
/// Counts for the staff home screen; each is null when the caller lacks the matching permission (<c>bookings.manage</c>,
/// <c>shop.fulfil</c>, <c>checkin.manage</c>; the join requests count needs <c>checkin.manage</c> too). The list behind
/// <c>PendingJoinRequests</c> is <c>GET /gyms/mine/join-requests</c>.
/// </summary>
public sealed record StaffShortcutsDto(int? PendingBookings, int? OpenReservations, int? TodaysCheckIns, int? PendingJoinRequests);
