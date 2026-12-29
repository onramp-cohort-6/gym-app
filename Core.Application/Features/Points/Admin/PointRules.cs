using FluentValidation;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Points;

namespace Core.Application.Features.Points.Admin;

/// <summary>The gym's point rules in the order of the gym defaults, then any other by code (<c>GET /point-rules</c>, <c>points.rules.manage</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetPointRulesQuery : IQuery<ListResponse<PointRuleDto>>;

public sealed class GetPointRulesQueryHandler(
    ICallerContextService callerContextService,
    IPointAdminRepository rules) : IRequestHandler<GetPointRulesQuery, Result<ListResponse<PointRuleDto>>>
{
    public async Task<Result<ListResponse<PointRuleDto>>> Handle(GetPointRulesQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return Result<ListResponse<PointRuleDto>>.Failure(caller.Error);

        var order = GymDefaults.PointRules.Select((r, i) => (r.Code, i)).ToDictionary(x => x.Code, x => x.i);
        var rows = (await rules.ListRulesAsync(cancellationToken))
            .OrderBy(r => order.GetValueOrDefault(r.Code, int.MaxValue)).ThenBy(r => r.Code, StringComparer.Ordinal)
            .Select(r => new PointRuleDto(r.Code, r.Points, r.IsEnabled)).ToList();
        return Result<ListResponse<PointRuleDto>>.Success(new ListResponse<PointRuleDto>(rows));
    }
}

/// <summary>
/// Changes what a rule pays or switches it on or off (<c>PUT /point-rules/{code}</c>). A rule that is off, or pays 0, stops earning at
/// once: the ledger reads it on every award. 404 <c>PointRule.NotFound</c> for a code the gym does not have.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record UpdatePointRuleCommand(string Code, int Points, bool IsEnabled) : ICommand<PointRuleDto>;

public sealed class UpdatePointRuleCommandValidator : AbstractValidator<UpdatePointRuleCommand>
{
    public const int MaxPoints = 10_000;

    public UpdatePointRuleCommandValidator() =>
        RuleFor(x => x.Points).InclusiveBetween(0, MaxPoints).WithErrorCode("PointRule.PointsOutOfRange").WithMessage($"Points must be between 0 and {MaxPoints}.");
}

public sealed class UpdatePointRuleCommandHandler(
    ICallerContextService callerContextService,
    IPointAdminRepository rules,
    IActivityLogService activityLogService) : IRequestHandler<UpdatePointRuleCommand, Result<PointRuleDto>>
{
    public async Task<Result<PointRuleDto>> Handle(UpdatePointRuleCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PointRuleDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var rule = await rules.GetRuleAsync(request.Code, cancellationToken);
        if (rule is null)
            return Result<PointRuleDto>.Failure(Error.NotFound("PointRule.NotFound", "This point rule does not exist."));

        var (oldPoints, oldEnabled) = (rule.Points, rule.IsEnabled);
        rule.Points = request.Points;
        rule.IsEnabled = request.IsEnabled;
        await rules.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "PointRule", rule.Id, "Changed",
            System.Text.Json.JsonSerializer.Serialize(new { rule.Code, from = new { points = oldPoints, enabled = oldEnabled }, to = new { points = rule.Points, enabled = rule.IsEnabled } }),
            cancellationToken);
        return Result<PointRuleDto>.Success(new PointRuleDto(rule.Code, rule.Points, rule.IsEnabled));
    }
}
