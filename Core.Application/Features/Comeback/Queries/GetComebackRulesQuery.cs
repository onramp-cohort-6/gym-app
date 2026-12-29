using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Comeback.Contracts;

namespace Core.Application.Features.Comeback.Queries;

[RequiresFeature(FeatureRegistry.Keys.GymComeback)]
public sealed record GetComebackRulesQuery : IQuery<ListResponse<ComebackRuleDto>>;

public sealed class GetComebackRulesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IComebackRepository comeback) : IRequestHandler<GetComebackRulesQuery, Result<ListResponse<ComebackRuleDto>>>
{
    public async Task<Result<ListResponse<ComebackRuleDto>>> Handle(GetComebackRulesQuery request, CancellationToken cancellationToken)
    {
        var caller = await ComebackGym.CallerAsync(callerContextService, workspaces, cancellationToken);
        if (!caller.IsSuccess)
            return Result<ListResponse<ComebackRuleDto>>.Failure(caller.Error);

        var rules = await comeback.ListRulesAsync(cancellationToken);
        return Result<ListResponse<ComebackRuleDto>>.Success(new ListResponse<ComebackRuleDto>(rules.Select(ComebackRuleMapping.ToDto).ToList()));
    }
}
