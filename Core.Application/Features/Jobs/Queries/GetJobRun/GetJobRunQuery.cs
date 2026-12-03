using Core.Application.Common.Cqrs;
using Core.Application.Features.Jobs.Common;

namespace Core.Application.Features.Jobs.Queries.GetJobRun;

public sealed record GetJobRunQuery(Guid RunId) : IQuery<JobRunDetailResponse>;
