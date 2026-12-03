using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Jobs.Common;
using MediatR;

namespace Core.Application.Features.Jobs.Commands.UpdateJobSchedule;

public sealed class UpdateJobScheduleCommandHandler(
    ICallerContextService callerContext,
    IJobRepository repository,
    IJobCronService cronService,
    IJobScheduleSynchronizer scheduleSynchronizer) : IRequestHandler<UpdateJobScheduleCommand, Result<JobDetailResponse>>
{
    public async Task<Result<JobDetailResponse>> Handle(UpdateJobScheduleCommand request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<JobDetailResponse>.Failure(caller.Error);
        if (!caller.Value!.IsPlatformAdmin)
            return Result<JobDetailResponse>.Failure(Error.Forbidden("Jobs.SuperAdminOnly", "SuperAdmin access required."));

        if (request.LogRetentionDays is < 1 or > 365 || request.MaxLogLinesPerRun is < 1000 or > 200000)
            return Result<JobDetailResponse>.Failure(Error.Validation("Jobs.InvalidRetention", "Retention must be 1–365 days and the log cap 1,000–200,000 lines."));

        var described = cronService.Describe(request.CronExpression, request.TimeZoneId, DateTimeOffset.UtcNow, 5);
        if (!described.IsValid)
        {
            var code = described.ErrorCode ?? "Jobs.InvalidCron";
            var message = described.ErrorMessage ?? "Invalid cron expression.";
            return Result<JobDetailResponse>.Failure(Error.Validation(code, message));
        }

        var definition = await repository.GetByKeyForUpdateAsync(request.Key, cancellationToken);
        if (definition is null)
            return Result<JobDetailResponse>.Failure(Error.NotFound("Jobs.NotFound", "Job not found."));

        definition.CronExpression = request.CronExpression;
        definition.TimeZoneId = request.TimeZoneId;
        definition.IsEnabled = request.IsEnabled;
        definition.LogRetentionDays = request.LogRetentionDays;
        definition.MaxLogLinesPerRun = request.MaxLogLinesPerRun;

        await repository.SaveChangesAsync(cancellationToken);
        await scheduleSynchronizer.SyncAsync(cancellationToken);

        var summary = (await repository.GetSummariesAsync(null, null, cancellationToken)).Single(s => s.Definition.Id == definition.Id);
        return Result<JobDetailResponse>.Success(new JobDetailResponse(
            definition.Key,
            definition.Name,
            definition.Description,
            definition.CronExpression,
            described.Description ?? "Schedule description unavailable.",
            definition.TimeZoneId,
            definition.IsEnabled,
            definition.LogRetentionDays,
            definition.MaxLogLinesPerRun,
            definition.IsEnabled ? described.NextOccurrences.ToList() : [],
            summary.LatestRun is null ? null : JobRunResponse.From(summary.LatestRun),
            summary.TotalRuns,
            summary.SucceededRuns,
            summary.FailedRuns,
            summary.AverageDurationMs,
            summary.LastSucceededAt,
            summary.LastFailedAt));
    }
}
