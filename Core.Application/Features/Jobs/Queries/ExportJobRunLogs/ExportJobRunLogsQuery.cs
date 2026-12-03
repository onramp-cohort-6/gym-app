using Core.Application.Common.Cqrs;
using Core.Domain.Jobs;

namespace Core.Application.Features.Jobs.Queries.ExportJobRunLogs;

public sealed record ExportJobRunLogsQuery(Guid RunId, JobLogLevel? MinLevel = null) : IQuery<ExportJobRunLogsResponse>;

public sealed record ExportJobRunLogsResponse(string JobKey, Guid RunId, string Content);
