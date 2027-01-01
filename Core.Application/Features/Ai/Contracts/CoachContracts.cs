using System.Text.Json.Serialization;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Ai.Contracts;

/// <summary>State of a coach plan (ER: <c>CoachPlans.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CoachPlanStatus>))]
public enum CoachPlanStatus
{
    Draft,
    Accepted,
    Declined,
}

/// <summary>Body of <c>POST /coach/plans</c>: what the member wants and when they can train.</summary>
public sealed record CreateCoachPlanRequest(
    string Goal, ExperienceLevel ExperienceLevel, IReadOnlyList<PreferredTimeSlot> PreferredTimes, string? Notes);

/// <summary>One suggested session: a real session of one of this gym's services, with the coach's reason.</summary>
public sealed record CoachPlanItemDto(
    Guid Id, string Title, string Note, Guid ServiceId, Guid SessionId, DateTimeOffset StartsAt, string? CoachName, decimal? Price,
    bool RequiresApproval);

/// <summary>A week plan. <see cref="Disclaimer"/> is always set: the plan is a suggestion, not medical advice.</summary>
public sealed record CoachPlanDto(
    Guid Id, CoachPlanStatus Status, string Goal, string Summary, string Disclaimer, IReadOnlyList<CoachPlanItemDto> Items);
