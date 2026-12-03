using System.Text;
using System.Text.Json;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using MediatR;

namespace Core.Application.Features.Jobs.Queries.ExportJobRunLogs;

public sealed class ExportJobRunLogsQueryHandler(ICallerContextService callerContext, IJobRepository repository)
    : IRequestHandler<ExportJobRunLogsQuery, Result<ExportJobRunLogsResponse>>
{
    public async Task<Result<ExportJobRunLogsResponse>> Handle(ExportJobRunLogsQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<ExportJobRunLogsResponse>.Failure(caller.Error);
        if (!caller.Value!.IsPlatformAdmin)
            return Result<ExportJobRunLogsResponse>.Failure(Error.Forbidden("Jobs.SuperAdminOnly", "SuperAdmin access required."));

        if (request.MinLevel is { } level && !Enum.IsDefined(level))
            return Result<ExportJobRunLogsResponse>.Failure(Error.Validation("Jobs.InvalidRange", "Invalid log level."));

        var run = await repository.GetRunByIdAsync(request.RunId, cancellationToken);
        if (run is null)
            return Result<ExportJobRunLogsResponse>.Failure(Error.NotFound("Jobs.RunNotFound", "Job run not found."));

        var logs = await repository.GetAllRunLogsAsync(request.RunId, request.MinLevel, cancellationToken);
        var sb = new StringBuilder();
        foreach (var log in logs)
        {
            var source = string.IsNullOrWhiteSpace(log.Source) ? "-" : log.Source;
            sb.Append($"{log.Timestamp:yyyy-MM-dd HH:mm:ss.fff}Z +{log.ElapsedMs}ms {log.Level.ToString().ToUpperInvariant()} [{source}] {log.Message}");
            sb.AppendLine();

            if (!string.IsNullOrWhiteSpace(log.Data))
            {
                using var doc = JsonDocument.Parse(log.Data);
                sb.AppendLine($"  data: {JsonSerializer.Serialize(doc.RootElement)}");
            }

            if (!string.IsNullOrWhiteSpace(log.Exception))
            {
                foreach (var line in log.Exception.Split(Environment.NewLine))
                {
                    sb.Append("  ");
                    sb.AppendLine(line);
                }
            }
        }

        return Result<ExportJobRunLogsResponse>.Success(new ExportJobRunLogsResponse(run.JobKey, request.RunId, sb.ToString()));
    }
}
