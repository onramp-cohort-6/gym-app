using System.Text.Json.Serialization;

namespace Core.Application.Features.Gyms.Contracts;

/// <summary>A member as other screens show them (docs/gym/api-contract.md: member, partner, coach, reportedUser).</summary>
public sealed record MemberRef(Guid UserId, string DisplayName, string? AvatarUrl);

/// <summary>One preferred training time: a weekday and a gym-local from/to (P.6L: "preferredTimes is always a list of day, from and to").</summary>
public sealed record PreferredTimeSlot(
    [property: JsonConverter(typeof(JsonStringEnumConverter<DayOfWeek>))] DayOfWeek Day,
    TimeOnly From,
    TimeOnly To);

/// <summary>Training experience on a member profile.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExperienceLevel>))]
public enum ExperienceLevel
{
    Beginner,
    Intermediate,
    Advanced,
}

/// <summary>Kind of chat conversation. <c>General</c> is the gym channel (ER v4.2 column value <c>GymChannel</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ConversationType>))]
public enum ConversationType
{
    General,
    Direct,
}
