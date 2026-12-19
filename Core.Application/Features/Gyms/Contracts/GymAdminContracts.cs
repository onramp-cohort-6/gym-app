using System.Text.Json.Serialization;
using Core.Application.Features.Memberships.Contracts;

namespace Core.Application.Features.Gyms.Contracts;

/// <summary>Membership state of a gym member (filter of <c>GET /gyms/mine/members</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<GymMemberStatus>))]
public enum GymMemberStatus { Active, Left }

public sealed record GymSettingsDto(string? Address, string? Phone, string? Description, decimal? Latitude, decimal? Longitude, int CheckInRadiusMeters, int BookingCancelWindowHours, int PartnerRequestExpiryDays, int DeclineWaitDays);

public sealed record UpdateGymSettingsRequest(string? Address, string? Phone, string? Description, decimal? Latitude, decimal? Longitude, int CheckInRadiusMeters, int BookingCancelWindowHours, int PartnerRequestExpiryDays, int DeclineWaitDays);

public sealed record GymMemberRowDto(Guid UserId, string DisplayName, string? AvatarUrl, string RoleName, int Points, DateTimeOffset? LastVisitAt, SubscriptionStatus? SubscriptionStatus);

public sealed record GymMemberDetailDto(
    Guid UserId, string FirstName, string LastName, string DisplayName, string? AvatarUrl, string? MemberNumber, string RoleName,
    GymMemberStatus Status, DateTimeOffset JoinedAt, int Points, int LifetimePoints, string LevelName, DateTimeOffset? LastVisitAt,
    SubscriptionDto? CurrentSubscription, IReadOnlyList<DueDto> OpenDues);

public sealed record MemberLookupDto(Guid UserId, string DisplayName, string? AvatarUrl, string? MemberNumber);

public sealed record GymDashboardDto(int MembersToday, int CheckInsToday, int BookingsToday, int OverdueDues, int OpenReports, int ComebackReturned, int ComebackTracking);
