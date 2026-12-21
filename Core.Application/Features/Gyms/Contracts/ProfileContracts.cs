using System.Text.Json.Serialization;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Contracts;

/// <summary>Which code a join preview matched: the gym's own code or a member's invite code.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<JoinCodeKind>))]
public enum JoinCodeKind
{
    Gym,
    Member,
}

/// <summary>Body of <c>POST /gyms/join/preview</c>: a gym code or a member invite code.</summary>
public sealed record JoinPreviewRequest(string Code);

/// <summary>What the join screen shows before the member confirms.</summary>
/// <remarks><see cref="RequiresApproval"/> is <c>GymSettings.JoinRequiresApproval</c> (ER v4.2): joining then creates a Pending membership.</remarks>
public sealed record JoinPreviewDto(string GymName, string? LogoUrl, string? Address, string? Description, JoinCodeKind CodeKind, bool RequiresApproval);

/// <summary>
/// The caller's own profile in the session gym. <see cref="Gender"/> is the starter enum, sent as a number
/// like every starter enum; <see cref="DateOfBirth"/> is <c>ddMMyyyy</c>.
/// </summary>
public sealed record MyProfileDto(
    Guid UserId,
    string FirstName,
    string LastName,
    string DisplayName,
    string? AvatarUrl,
    string? Username,
    string? MemberNumber,
    string? Bio,
    string? Goals,
    ExperienceLevel? ExperienceLevel,
    IReadOnlyList<PreferredTimeSlot> PreferredTimes,
    DateOnly? DateOfBirth,
    Gender? Gender,
    string LevelName,
    bool LookingForPartner,
    bool ShowOnLeaderboard,
    bool PushEnabled,
    bool InAppEnabled);

/// <summary>Body of <c>PUT /me/profile</c>.</summary>
public sealed record UpdateMyProfileRequest(
    string FirstName,
    string LastName,
    string? Bio,
    string? Goals,
    ExperienceLevel? ExperienceLevel,
    IReadOnlyList<PreferredTimeSlot>? PreferredTimes,
    DateOnly? DateOfBirth,
    Gender? Gender);

/// <summary>Body of <c>PUT /me/preferences</c>: an omitted (null) field stays unchanged.</summary>
public sealed record UpdatePreferencesRequest(bool? LookingForPartner, bool? ShowOnLeaderboard, bool? PushEnabled, bool? InAppEnabled);

/// <summary>The four preference values after a change.</summary>
public sealed record PreferencesDto(bool LookingForPartner, bool ShowOnLeaderboard, bool PushEnabled, bool InAppEnabled);

/// <summary>The caller's member invite code (10 characters, made on first use).</summary>
public sealed record InviteCodeDto(string InviteCode);

/// <summary>Body of <c>POST /gyms/mine/leave</c>.</summary>
public sealed record LeaveGymRequest(bool HideMyContent);

/// <summary>Result of leaving the session gym.</summary>
public sealed record LeaveGymDto(DateTimeOffset LeftAt, bool ContentHidden);

/// <summary>Body of <c>PUT /gyms/mine/members/{userId}/content-hidden</c>.</summary>
public sealed record SetContentHiddenRequest(bool Hide);

/// <summary>Whether a former member's posts, comments and chat messages are hidden.</summary>
public sealed record ContentHiddenDto(Guid UserId, bool ContentHidden);
