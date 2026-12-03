using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Jobs;
using MediatR;

namespace Core.Application.Features.Jobs.Commands.RunJobRunLogRetention;

public sealed class RunJobRunLogRetentionCommandHandler(
    IJobRepository repository,
    IJobExecutionContextAccessor executionContextAccessor) : IRequestHandler<RunJobRunLogRetentionCommand, Result<int>>
{
    public async Task<Result<int>> Handle(RunJobRunLogRetentionCommand request, CancellationToken cancellationToken)
    {
        var context = executionContextAccessor.Current;
        var definitions = await repository.GetDefinitionsForSchedulingAsync(cancellationToken);
        var totalDeleted = 0;
        var processed = 0;
        var total = definitions.Count;

        foreach (var definition in definitions)
        {
            processed++;
            var cutoff = DateTimeOffset.UtcNow.AddDays(-definition.LogRetentionDays);
            context.Log(JobLogLevel.Information,
                $"Retention sweep started for '{definition.Key}'.",
                new { cutoff, definition.LogRetentionDays, definition.Id },
                source: "JobRunLogRetention");

            var deletedForDefinition = 0;
            while (true)
            {
                var (deleted, _) = await repository.DeleteRunLogsOlderThanAsync(
                    definition.Id, cutoff, 5000, cancellationToken);
                deletedForDefinition += deleted;
                totalDeleted += deleted;
                if (deleted == 0) break;

                context.Log(JobLogLevel.Debug,
                    $"Deleted log batch for '{definition.Key}'.",
                    new { deleted },
                    source: "JobRunLogRetention");
            }

            context.Log(JobLogLevel.Information,
                $"Retention sweep finished for '{definition.Key}'.",
                new { deletedForDefinition },
                source: "JobRunLogRetention");
            context.ReportProgress(processed, total, $"Processed {processed}/{total}");
        }

        return Result<int>.Success(totalDeleted);
    }
}
