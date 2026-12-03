using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Jobs.Common;
using MediatR;

namespace Core.Application.Features.Jobs.Queries.GetJobs;

public sealed class GetJobsQueryHandler(ICallerContextService callerContext, IJobRepository repository, IJobCronService cronService)
    : IRequestHandler<GetJobsQuery, Result<List<JobSummaryResponse>>>
{
    public async Task<Result<List<JobSummaryResponse>>> Handle(GetJobsQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<List<JobSummaryResponse>>.Failure(caller.Error);
        if (!caller.Value!.IsPlatformAdmin)
            return Result<List<JobSummaryResponse>>.Failure(Error.Forbidden("Jobs.SuperAdminOnly", "SuperAdmin access required."));
        if (request.From > request.To)
            return Result<List<JobSummaryResponse>>.Failure(Error.Validation("Jobs.InvalidRange", "From must not be after To."));

        var summaries = await repository.GetSummariesAsync(request.From, request.To, cancellationToken);
        return Result<List<JobSummaryResponse>>.Success(summaries.Select(s =>
        {
            var described = cronService.Describe(s.Definition.CronExpression, s.Definition.TimeZoneId, DateTimeOffset.UtcNow, 1);
            return new JobSummaryResponse(
                s.Definition.Key,
                s.Definition.Name,
                s.Definition.Description,
                s.Definition.CronExpression,
                described.Description ?? "Invalid schedule",
                s.Definition.TimeZoneId,
                s.Definition.IsEnabled,
                !s.Definition.IsEnabled || described.NextOccurrences.Count == 0 ? null : described.NextOccurrences[0],
                s.LatestRun is null ? null : JobRunResponse.From(s.LatestRun),
                s.TotalRuns,
                s.SucceededRuns,
                s.FailedRuns);
        }).ToList());
    }
}
