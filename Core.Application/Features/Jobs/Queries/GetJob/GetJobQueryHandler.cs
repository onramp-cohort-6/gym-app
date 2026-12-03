using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Jobs.Common;
using MediatR;

namespace Core.Application.Features.Jobs.Queries.GetJob;

public sealed class GetJobQueryHandler(
    ICallerContextService callerContext,
    IJobRepository repository,
    IJobCronService cronService) : IRequestHandler<GetJobQuery, Result<JobDetailResponse>>
{
    public async Task<Result<JobDetailResponse>> Handle(GetJobQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<JobDetailResponse>.Failure(caller.Error);
        if (!caller.Value!.IsPlatformAdmin)
            return Result<JobDetailResponse>.Failure(Error.Forbidden("Jobs.SuperAdminOnly", "SuperAdmin access required."));
        if (request.From > request.To)
            return Result<JobDetailResponse>.Failure(Error.Validation("Jobs.InvalidRange", "From must not be after To."));

        var definition = await repository.GetByKeyAsync(request.Key, cancellationToken);
        if (definition is null)
            return Result<JobDetailResponse>.Failure(Error.NotFound("Jobs.NotFound", "Job not found."));

        var summary = (await repository.GetSummariesAsync(request.From, request.To, cancellationToken))
            .Single(x => x.Definition.Id == definition.Id);
        var cron = cronService.Describe(definition.CronExpression, definition.TimeZoneId, DateTimeOffset.UtcNow, 5);

        return Result<JobDetailResponse>.Success(new JobDetailResponse(
            definition.Key,
            definition.Name,
            definition.Description,
            definition.CronExpression,
            cron.Description ?? "Invalid schedule",
            definition.TimeZoneId,
            definition.IsEnabled,
            definition.LogRetentionDays,
            definition.MaxLogLinesPerRun,
            definition.IsEnabled ? cron.NextOccurrences.ToList() : [],
            summary.LatestRun is null ? null : JobRunResponse.From(summary.LatestRun),
            summary.TotalRuns,
            summary.SucceededRuns,
            summary.FailedRuns,
            summary.AverageDurationMs,
            summary.LastSucceededAt,
            summary.LastFailedAt));
    }
}
