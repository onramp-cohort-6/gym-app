using System.Text.Json.Serialization;
using Core.Application.Features.Memberships.Contracts;

namespace Core.Application.Features.Gyms.Contracts;

/// <summary>Membership state of a gym member (filter of <c>GET /gyms/mine/members</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<GymMemberStatus>))]
/// <remarks>ER v4.2 <c>WorkspaceMemberships.Status</c>: Pending and Rejected come from join approval.</remarks>
public enum GymMemberStatus { Pending, Active, Rejected, Left }

public sealed record GymSettingsDto(string? Address, string? Phone, string? Description, decimal? Latitude, decimal? Longitude, int CheckInRadiusMeters, int BookingCancelWindowHours, int PartnerRequestExpiryDays, int DeclineWaitDays, bool JoinRequiresApproval);

/// <summary>
/// Body of <c>PUT /gyms/mine/settings</c>. <see cref="JoinRequiresApproval"/> is nullable on purpose: a missing value must be
/// refused (422), never read as false, because false would open the gym to anyone with the code.
/// </summary>
public sealed record UpdateGymSettingsRequest(string? Address, string? Phone, string? Description, decimal? Latitude, decimal? Longitude, int CheckInRadiusMeters, int BookingCancelWindowHours, int PartnerRequestExpiryDays, int DeclineWaitDays, bool? JoinRequiresApproval);

public sealed record GymMemberRowDto(Guid UserId, string DisplayName, string? AvatarUrl, string RoleName, int Points, DateTimeOffset? LastVisitAt, SubscriptionStatus? SubscriptionStatus);

public sealed record GymMemberDetailDto(
    Guid UserId, string FirstName, string LastName, string DisplayName, string? AvatarUrl, string? MemberNumber, string RoleName,
    GymMemberStatus Status, DateTimeOffset JoinedAt, int Points, int LifetimePoints, string LevelName, DateTimeOffset? LastVisitAt,
    SubscriptionDto? CurrentSubscription, IReadOnlyList<DueDto> OpenDues);

public sealed record MemberLookupDto(Guid UserId, string DisplayName, string? AvatarUrl, string? MemberNumber);

/// <summary>
/// A join waiting for (or refused by) the gym (ER v4.2 join approval). <see cref="ReferredByName"/> is the member whose invite
/// code was used; <see cref="DecidedAt"/> and <see cref="DecidedByName"/> are set once someone approved or rejected it.
/// <see cref="IsBlocked"/> says whether this gym blocked the person (M1.21-A; always false until blocking is built).
/// </summary>
public sealed record JoinRequestRowDto(
    Guid UserId, string DisplayName, string? AvatarUrl, DateTimeOffset RequestedAt, GymMemberStatus Status,
    string? ReferredByName, DateTimeOffset? DecidedAt, string? DecidedByName, bool IsBlocked);

/// <summary>Body of <c>POST /gyms/mine/members/{userId}/reject</c>. The reason (max 200) only goes into the member's notification; it is not stored.</summary>
public sealed record RejectJoinRequest(string? Reason);

/// <summary>The answer of <c>POST /gyms/join</c>: the gym and where the membership stands (Pending while the gym needs approval, else Active).</summary>
public sealed record JoinGymResult(Guid GymId, GymMemberStatus Status);

/// <summary>The outcome of approving or rejecting a join.</summary>
public sealed record JoinDecisionDto(Guid UserId, GymMemberStatus Status, DateTimeOffset DecidedAt);

/// <summary>Body of <c>POST /gyms/mine/members/{userId}/remove</c>. <see cref="HideContent"/> hides the person's posts and messages once (default false).</summary>
public sealed record RemoveMemberRequest(bool? HideContent);

/// <summary>A member staff removed: the membership is now Left.</summary>
public sealed record MemberRemovedDto(Guid UserId, GymMemberStatus Status, DateTimeOffset LeftAt);

public sealed record GymDashboardDto(int MembersToday, int CheckInsToday, int BookingsToday, int OverdueDues, int OpenReports, int ComebackReturned, int ComebackTracking);
