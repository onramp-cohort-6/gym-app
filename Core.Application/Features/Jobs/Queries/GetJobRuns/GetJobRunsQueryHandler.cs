using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Jobs.Common;
using MediatR;

namespace Core.Application.Features.Jobs.Queries.GetJobRuns;

public sealed class GetJobRunsQueryHandler(ICallerContextService callerContext, IJobRepository repository)
    : IRequestHandler<GetJobRunsQuery, Result<PagedJobRunsResponse>>
{
    public async Task<Result<PagedJobRunsResponse>> Handle(GetJobRunsQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<PagedJobRunsResponse>.Failure(caller.Error);
        if (!caller.Value!.IsPlatformAdmin)
            return Result<PagedJobRunsResponse>.Failure(Error.Forbidden("Jobs.SuperAdminOnly", "SuperAdmin access required."));
        if (request.From > request.To)
            return Result<PagedJobRunsResponse>.Failure(Error.Validation("Jobs.InvalidRange", "From must not be after To."));
        if (request.Page < 1 || request.PageSize is < 1 or > 100)
            return Result<PagedJobRunsResponse>.Failure(Error.Validation("Jobs.InvalidPage", "Page must be positive and pageSize must be between 1 and 100."));
        if (request.Status is { } status && !Enum.IsDefined(status))
            return Result<PagedJobRunsResponse>.Failure(Error.Validation("Jobs.InvalidRange", "Invalid run status."));
        var definition = await repository.GetByKeyAsync(request.Key, cancellationToken);
        if (definition is null)
            return Result<PagedJobRunsResponse>.Failure(Error.NotFound("Jobs.NotFound", "Job not found."));
        var (items, count) = await repository.GetRunsAsync(definition.Id, request.Status, request.From, request.To, request.Page, request.PageSize, cancellationToken);
        return Result<PagedJobRunsResponse>.Success(new PagedJobRunsResponse(items.Select(JobRunResponse.From).ToList(), request.Page, request.PageSize, count));
    }
}
