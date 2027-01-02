using Core.Domain.Ai;
using Core.Domain.Bookings;

namespace Core.Application.Features.Ai.Coach;

/// <summary>A plan item with the service and session it points to.</summary>
public sealed record CoachPlanItemRecord(
    Guid Id, int SortOrder, string Note, Guid? ServiceId, string? ServiceName, Guid? SessionId, DateTimeOffset? StartsAt,
    string? CoachFirstName, string? CoachLastName, string? CoachUsername, decimal? Price, bool RequiresApproval,
    Guid? BookingId = null);

public sealed record CoachPlanRecord(
    Guid Id, CoachPlanState Status, string Goal, string Summary, IReadOnlyList<CoachPlanItemRecord> Items);

/// <summary>The member's coach plans. Every call is subject to the tenancy filter (the session gym).</summary>
public interface ICoachPlanRepository
{
    /// <summary>Saves the plan and its items in one transaction.</summary>
    Task AddAsync(CoachPlan plan, IReadOnlyList<CoachPlanItem> items, CancellationToken cancellationToken = default);

    /// <summary>The member's own plan with its items in order, or null for a missing one or someone else's.</summary>
    Task<CoachPlanRecord?> GetAsync(Guid planId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// One conditional update of the member's own plan from <paramref name="from"/> to <paramref name="to"/> (of two parallel
    /// answers only one wins). False when the plan is missing, someone else's or not in <paramref name="from"/>.
    /// </summary>
    Task<bool> TryMoveAsync(Guid planId, Guid userId, CoachPlanState from, CoachPlanState to, CancellationToken cancellationToken = default);

    /// <summary>Stores the request made for an item, only while the item has none. False when it already had one.</summary>
    Task<bool> TrySetBookingAsync(Guid itemId, Guid bookingId, CancellationToken cancellationToken = default);

    /// <summary>The status of each booking (of the session gym), for items that were requested before.</summary>
    Task<IReadOnlyDictionary<Guid, BookingStatus>> GetBookingStatusesAsync(IReadOnlyCollection<Guid> bookingIds, CancellationToken cancellationToken = default);
}
