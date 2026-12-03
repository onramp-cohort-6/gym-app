using Core.Application.Common.Cqrs;
using Core.Application.Features.Jobs.Common;
using Core.Domain.Jobs;

namespace Core.Application.Features.Jobs.Queries.GetJobRunLogs;

public sealed record GetJobRunLogsQuery(
    Guid RunId,
    long AfterSequence = 0,
    int Take = 500,
    JobLogLevel? MinLevel = null) : IQuery<JobRunLogsPageResponse>;
