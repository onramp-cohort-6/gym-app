using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Comeback.Contracts;
using Core.Domain.Comeback;

namespace Core.Application.Features.Comeback.Commands;

/// <summary><c>POST /comeback/rules</c> (no id) and <c>PUT /comeback/rules/{id}</c>. The controller requires <c>notifications.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymComeback)]
public sealed record SaveComebackRuleCommand(Guid? Id, SaveComebackRuleRequest Rule) : ICommand<ComebackRuleDto>;

public sealed class SaveComebackRuleCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IComebackRepository comeback,
    IActivityLogService activityLogService) : IRequestHandler<SaveComebackRuleCommand, Result<ComebackRuleDto>>
{
    public async Task<Result<ComebackRuleDto>> Handle(SaveComebackRuleCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await ComebackGym.CallerAsync(callerContextService, workspaces, cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ComebackRuleDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (ComebackRuleMapping.Check(request.Rule) is { } invalid)
            return Result<ComebackRuleDto>.Failure(invalid);

        ComebackRule rule;
        if (request.Id is { } id)
        {
            var existing = await comeback.GetRuleAsync(id, cancellationToken);
            if (existing is null)
                return Result<ComebackRuleDto>.Failure(ComebackRuleMapping.NotFound);
            rule = existing;
        }
        else
        {
            rule = new ComebackRule { Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId };
            comeback.Add(rule);
        }

        ComebackRuleMapping.Apply(rule, request.Rule);
        await comeback.SaveChangesAsync(cancellationToken);
        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "ComebackRule", rule.Id, request.Id is null ? "Created" : "Updated",
            cancellationToken: cancellationToken);

        return Result<ComebackRuleDto>.Success(ComebackRuleMapping.ToDto(rule));
    }
}
