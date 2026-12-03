using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Jobs.Common;
using MediatR;

namespace Core.Application.Features.Jobs.Queries.GetJobRun;

public sealed class GetJobRunQueryHandler(ICallerContextService callerContext, IJobRepository repository)
    : IRequestHandler<GetJobRunQuery, Result<JobRunDetailResponse>>
{
    public async Task<Result<JobRunDetailResponse>> Handle(GetJobRunQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<JobRunDetailResponse>.Failure(caller.Error);
        if (!caller.Value!.IsPlatformAdmin)
            return Result<JobRunDetailResponse>.Failure(Error.Forbidden("Jobs.SuperAdminOnly", "SuperAdmin access required."));

        var run = await repository.GetRunByIdAsync(request.RunId, cancellationToken);
        if (run is null)
            return Result<JobRunDetailResponse>.Failure(Error.NotFound("Jobs.RunNotFound", "Job run not found."));

        var response = new JobRunDetailResponse(
            run.Run.Id, run.Run.Status, run.Run.ScheduledAt, run.Run.StartedAt, run.Run.CompletedAt,
            run.Run.TriggeredBy, run.Run.TriggeredByName, run.Run.Error, run.Run.ProgressPercent,
            run.Run.ProcessedItems, run.Run.TotalItems, run.Run.ProgressMessage, run.Run.DurationMs,
            run.Run.LogCount, run.JobKey, run.JobName);
        return Result<JobRunDetailResponse>.Success(response);
    }
}
