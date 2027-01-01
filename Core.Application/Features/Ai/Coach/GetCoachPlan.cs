using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using MediatR;

namespace Core.Application.Features.Ai.Coach;

/// <summary><c>GET /coach/plans/{id}</c>: one of my plans.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiCoach)]
public sealed record GetCoachPlanQuery(Guid Id) : IQuery<CoachPlanDto>;

public sealed class GetCoachPlanQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    ICoachPlanRepository repository) : IRequestHandler<GetCoachPlanQuery, Result<CoachPlanDto>>
{
    public async Task<Result<CoachPlanDto>> Handle(GetCoachPlanQuery request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<CoachPlanDto>.Failure(access.Error);

        var plan = await repository.GetAsync(request.Id, access.Value!.UserId, cancellationToken);
        return plan is null ? Result<CoachPlanDto>.Failure(CoachErrors.PlanNotFound) : Result<CoachPlanDto>.Success(CoachPlanMapping.ToDto(plan));
    }
}
