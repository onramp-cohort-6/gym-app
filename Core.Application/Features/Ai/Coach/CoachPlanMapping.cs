using Core.Application.Features.Ai.Contracts;
using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Coach;

internal static class CoachPlanMapping
{
    public static CoachPlanStatus ToContract(CoachPlanState state) => state switch
    {
        CoachPlanState.Accepted => CoachPlanStatus.Accepted,
        CoachPlanState.Declined => CoachPlanStatus.Declined,
        _ => CoachPlanStatus.Draft,
    };

    public static CoachPlanDto ToDto(CoachPlanRecord plan) => new(
        plan.Id, ToContract(plan.Status), plan.Goal, plan.Summary, CoachPlanning.Disclaimer,
        // An item always has its service and session when the coach made it; they are nullable only for later states of the table.
        plan.Items.Where(i => i is { ServiceId: not null, SessionId: not null, StartsAt: not null }).Select(i => new CoachPlanItemDto(
            i.Id, i.ServiceName ?? string.Empty, i.Note, i.ServiceId!.Value, i.SessionId!.Value, i.StartsAt!.Value,
            i.CoachFirstName is null && i.CoachLastName is null && i.CoachUsername is null
                ? null
                : CoachPlanning.DisplayName(i.CoachFirstName, i.CoachLastName, i.CoachUsername),
            i.Price, i.RequiresApproval)).ToList());
}
