using Core.Application.Common.Cqrs;
using Core.Application.Features.Jobs.Common;

namespace Core.Application.Features.Jobs.Queries.GetJobs;

public sealed record GetJobsQuery(DateTimeOffset? From = null, DateTimeOffset? To = null) : IQuery<List<JobSummaryResponse>>;
