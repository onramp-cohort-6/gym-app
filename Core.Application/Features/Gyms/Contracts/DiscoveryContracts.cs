using System.Text.Json.Serialization;

namespace Core.Application.Features.Gyms.Contracts;

/// <summary>One choice of a directory list, in both languages. <see cref="Code"/> is what requests and responses carry.</summary>
public sealed record DirectoryOptionDto(string Code, string NameEn, string NameAr);

/// <summary>The fixed lists behind <c>GET /directory/options</c>.</summary>
public sealed record DirectoryOptionsDto(IReadOnlyList<DirectoryOptionDto> Cities, IReadOnlyList<DirectoryOptionDto> Amenities);

/// <summary>One opening range of the whole gym on one weekday, gym-local. Not the hours of a space.</summary>
public sealed record GymOpeningHoursDto(
    [property: JsonConverter(typeof(JsonStringEnumConverter<DayOfWeek>))] DayOfWeek DayOfWeek,
    TimeOnly OpensAt,
    TimeOnly ClosesAt);

/// <summary>A listed gym in the public directory list. Public: every field is visible without an account.</summary>
public sealed record DirectoryGymRowDto(Guid GymId, string Name, string? LogoUrl, string City, string? Area);

/// <summary>
/// The public profile of a listed gym. This is the complete public field list: a new field here is visible to anyone.
/// <see cref="Phone"/> is null unless the gym turned "show phone" on.
/// </summary>
public sealed record DirectoryGymDto(
    Guid GymId, string Name, string? LogoUrl, string? Description, string City, string? Area, string Address,
    decimal Latitude, decimal Longitude, IReadOnlyList<GymOpeningHoursDto> OpeningHours, IReadOnlyList<string> Amenities,
    string? Phone);

/// <summary>
/// The listing of the session gym as its admin edits it. <see cref="Name"/>, <see cref="LogoUrl"/> and <see cref="Phone"/>
/// are read only here (workspace settings and gym settings change them), so the dashboard can preview the public profile.
/// </summary>
public sealed record GymListingDto(
    bool IsListed, string Name, string? LogoUrl, string? Description, string? City, string? Area, string? Address,
    decimal? Latitude, decimal? Longitude, string? Phone, bool ShowPhone,
    IReadOnlyList<GymOpeningHoursDto> OpeningHours, IReadOnlyList<string> Amenities);

/// <summary>
/// Body of <c>PUT /gyms/mine/listing</c>: a full replacement. <see cref="IsListed"/>, <see cref="ShowPhone"/>,
/// <see cref="OpeningHours"/> and <see cref="Amenities"/> are nullable on purpose: a missing value is refused (422),
/// never read as false or as an empty list.
/// </summary>
public sealed record UpdateGymListingRequest(
    bool? IsListed, string? Description, string? City, string? Area, string? Address, decimal? Latitude, decimal? Longitude,
    bool? ShowPhone, IReadOnlyList<GymOpeningHoursDto>? OpeningHours, IReadOnlyList<string>? Amenities);

/// <summary>How a waiting join was made. Only directory requests count toward the request limits.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<JoinRequestSource>))]
public enum JoinRequestSource { Directory, Code }

/// <summary>Body of <c>POST /me/join-requests</c>.</summary>
public sealed record SendJoinRequestRequest(Guid GymId);

/// <summary>A pending join of the caller. <see cref="Id"/> is what <c>DELETE /me/join-requests/{id}</c> takes.</summary>
public sealed record MyJoinRequestDto(
    Guid Id, Guid GymId, string GymName, string? LogoUrl, JoinRequestSource Source, DateTimeOffset RequestedAt);

/// <summary>A person this gym blocked. Staff only: the person is never told.</summary>
public sealed record BlockedPersonDto(Guid UserId, string DisplayName, string? AvatarUrl, DateTimeOffset BlockedAt, string? BlockedByName);
