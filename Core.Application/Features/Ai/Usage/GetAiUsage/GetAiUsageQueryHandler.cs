using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Contracts;

namespace Core.Application.Features.Ai.Usage.GetAiUsage;

public sealed class GetAiUsageQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IGymTimeZoneProvider gymTimeZoneProvider,
    IAiUsageRepository usageRepository) : IRequestHandler<GetAiUsageQuery, Result<AiUsageDto>>
{
    public async Task<Result<AiUsageDto>> Handle(GetAiUsageQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<AiUsageDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<AiUsageDto>.Failure(Error.NotFound("Workspace.NotFound", "Gym not found."));
        var guard = await GymAdminGuard.CheckAsync(caller, workspace, workspaceMembershipRepository, cancellationToken);
        if (!guard.IsSuccess)
            return Result<AiUsageDto>.Failure(guard.Error);

        var zone = await gymTimeZoneProvider.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<AiUsageDto>.Failure(zone.Error);

        var startUtc = GymTime.LocalDayRangeUtc(request.From!.Value, zone.Value!).StartUtc;
        var endUtc = GymTime.LocalDayRangeUtc(request.To!.Value, zone.Value!).EndUtc;
        var rows = await usageRepository.ListAsync(caller.WorkspaceId, startUtc, endUtc, cancellationToken);

        var items = rows
            .GroupBy(r => (Date: GymTime.ToLocal(r.CreatedAt, zone.Value!).Date, r.Feature))
            .OrderBy(g => g.Key.Date).ThenBy(g => g.Key.Feature)
            .Select(g => new AiUsageItemDto(
                g.Key.Date, g.Key.Feature.ToString(), g.Count(),
                g.Sum(r => (long)r.PromptTokens), g.Sum(r => (long)r.CompletionTokens), g.Sum(r => r.CostUsd)))
            .ToList();
        var totals = new AiUsageTotalsDto(
            items.Sum(i => i.Requests), items.Sum(i => i.PromptTokens), items.Sum(i => i.CompletionTokens), items.Sum(i => i.CostUsd));
        return Result<AiUsageDto>.Success(new AiUsageDto(totals, items));
    }
}
