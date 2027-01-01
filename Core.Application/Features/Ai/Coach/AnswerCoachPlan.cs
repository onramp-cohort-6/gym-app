using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Ai;
using MediatR;

namespace Core.Application.Features.Ai.Coach;

/// <summary><c>POST /coach/plans/{id}/accept</c>: the member confirms a draft plan. Nothing is booked yet.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiCoach)]
public sealed record AcceptCoachPlanCommand(Guid Id) : ICommand<CoachPlanStateDto>;

/// <summary><c>POST /coach/plans/{id}/decline</c>: the member turns a draft plan down.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiCoach)]
public sealed record DeclineCoachPlanCommand(Guid Id) : ICommand<CoachPlanStateDto>;

/// <summary>Shared by accept and decline: one conditional update from Draft, so of two parallel answers only one wins.</summary>
internal static class CoachPlanAnswer
{
    public static async Task<Result<CoachPlanStateDto>> MoveAsync(
        Guid planId, CoachPlanState to, ICallerContextService callerContextService,
        IWorkspaceMembershipRepository membershipRepository, ICoachPlanRepository repository, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<CoachPlanStateDto>.Failure(access.Error);
        var userId = access.Value!.UserId;

        if (await repository.TryMoveAsync(planId, userId, CoachPlanState.Draft, to, cancellationToken))
            return Result<CoachPlanStateDto>.Success(new CoachPlanStateDto(planId, CoachPlanMapping.ToContract(to)));

        // The update changed nothing: either the plan is not mine (or missing) or it is no longer a draft.
        return await repository.GetAsync(planId, userId, cancellationToken) is null
            ? Result<CoachPlanStateDto>.Failure(CoachErrors.PlanNotFound)
            : Result<CoachPlanStateDto>.Failure(CoachErrors.PlanNotDraft);
    }
}

public sealed class AcceptCoachPlanCommandHandler(
    ICallerContextService callerContextService, IWorkspaceMembershipRepository membershipRepository, ICoachPlanRepository repository)
    : IRequestHandler<AcceptCoachPlanCommand, Result<CoachPlanStateDto>>
{
    public Task<Result<CoachPlanStateDto>> Handle(AcceptCoachPlanCommand request, CancellationToken cancellationToken) =>
        CoachPlanAnswer.MoveAsync(request.Id, CoachPlanState.Accepted, callerContextService, membershipRepository, repository, cancellationToken);
}

public sealed class DeclineCoachPlanCommandHandler(
    ICallerContextService callerContextService, IWorkspaceMembershipRepository membershipRepository, ICoachPlanRepository repository)
    : IRequestHandler<DeclineCoachPlanCommand, Result<CoachPlanStateDto>>
{
    public Task<Result<CoachPlanStateDto>> Handle(DeclineCoachPlanCommand request, CancellationToken cancellationToken) =>
        CoachPlanAnswer.MoveAsync(request.Id, CoachPlanState.Declined, callerContextService, membershipRepository, repository, cancellationToken);
}
