using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Jobs.Common;
using MediatR;

namespace Core.Application.Features.Jobs.Queries.GetJobRunLogs;

public sealed class GetJobRunLogsQueryHandler(ICallerContextService callerContext, IJobRepository repository)
    : IRequestHandler<GetJobRunLogsQuery, Result<JobRunLogsPageResponse>>
{
    public async Task<Result<JobRunLogsPageResponse>> Handle(GetJobRunLogsQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<JobRunLogsPageResponse>.Failure(caller.Error);
        if (!caller.Value!.IsPlatformAdmin)
            return Result<JobRunLogsPageResponse>.Failure(Error.Forbidden("Jobs.SuperAdminOnly", "SuperAdmin access required."));
        if (request.AfterSequence < 0)
            return Result<JobRunLogsPageResponse>.Failure(Error.Validation("Jobs.InvalidRange", "afterSequence must be zero or greater."));
        if (request.Take is < 1 or > 2000)
            return Result<JobRunLogsPageResponse>.Failure(Error.Validation("Jobs.InvalidRange", "take must be between 1 and 2000."));
        if (request.MinLevel is { } level && !Enum.IsDefined(level))
            return Result<JobRunLogsPageResponse>.Failure(Error.Validation("Jobs.InvalidRange", "Invalid log level."));

        var run = await repository.GetRunByIdAsync(request.RunId, cancellationToken);
        if (run is null)
            return Result<JobRunLogsPageResponse>.Failure(Error.NotFound("Jobs.RunNotFound", "Job run not found."));

        var page = await repository.GetRunLogsAsync(request.RunId, request.AfterSequence, request.Take, request.MinLevel, cancellationToken);
        return Result<JobRunLogsPageResponse>.Success(new JobRunLogsPageResponse(
            page.Items.Select(JobRunLogResponse.From).ToList(),
            page.LastSequence,
            page.HasMore,
            page.RunStatus));
    }
}
