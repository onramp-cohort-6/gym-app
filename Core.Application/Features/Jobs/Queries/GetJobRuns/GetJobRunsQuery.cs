using Core.Domain.Jobs;
using Core.Application.Common.Cqrs;
using Core.Application.Features.Jobs.Common;

namespace Core.Application.Features.Jobs.Queries.GetJobRuns;

public sealed record GetJobRunsQuery(string Key, int Page = 1, int PageSize = 20,
    JobRunStatus? Status = null, DateTimeOffset? From = null, DateTimeOffset? To = null) : IQuery<PagedJobRunsResponse>;
