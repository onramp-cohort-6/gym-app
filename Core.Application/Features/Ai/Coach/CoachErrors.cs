using Core.Application.Common;

namespace Core.Application.Features.Ai.Coach;

/// <summary>Error codes of the AI coach (docs/gym/error-codes.md).</summary>
public static class CoachErrors
{
    public static readonly Error NoMatchingSessions =
        Error.Validation("Coach.NoMatchingSessions", "No upcoming session fits this request. Try other times or another goal.");

    public static readonly Error PlanNotFound = Error.NotFound("Coach.PlanNotFound", "This plan was not found.");

    public static readonly Error PlanNotDraft = Error.Conflict("Coach.PlanNotDraft", "This plan was already accepted or declined.");

    public static readonly Error PlanNotAccepted = Error.Conflict("Coach.PlanNotAccepted", "Accept the plan before booking its sessions.");

    /// <summary>Per-item code in a bookings answer: the item is not part of this plan.</summary>
    public static readonly Error ItemNotFound = Error.NotFound("Coach.ItemNotFound", "This item is not part of the plan.");

    /// <summary>503: no chat model is set up, the provider is down or refused, or its answer was not a plan.</summary>
    public static readonly Error Unavailable =
        Error.ServiceUnavailable("Coach.Unavailable", "The coach is not available right now. Try again later.");

    /// <summary>429: the provider says there were too many calls.</summary>
    public static readonly Error RateLimited = Error.TooManyRequests("Coach.RateLimited", "Try again in a minute.");
}
