using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Coach;

/// <summary>A plan item with the service and session it points to.</summary>
public sealed record CoachPlanItemRecord(
    Guid Id, int SortOrder, string Note, Guid? ServiceId, string? ServiceName, Guid? SessionId, DateTimeOffset? StartsAt,
    string? CoachFirstName, string? CoachLastName, string? CoachUsername, decimal? Price, bool RequiresApproval);

public sealed record CoachPlanRecord(
    Guid Id, CoachPlanState Status, string Goal, string Summary, IReadOnlyList<CoachPlanItemRecord> Items);

/// <summary>The member's coach plans. Every call is subject to the tenancy filter (the session gym).</summary>
public interface ICoachPlanRepository
{
    /// <summary>Saves the plan and its items in one transaction.</summary>
    Task AddAsync(CoachPlan plan, IReadOnlyList<CoachPlanItem> items, CancellationToken cancellationToken = default);

    /// <summary>The member's own plan with its items in order, or null for a missing one or someone else's.</summary>
    Task<CoachPlanRecord?> GetAsync(Guid planId, Guid userId, CancellationToken cancellationToken = default);
}
