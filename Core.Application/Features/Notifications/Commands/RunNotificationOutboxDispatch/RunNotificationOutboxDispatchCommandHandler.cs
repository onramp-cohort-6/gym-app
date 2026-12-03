using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Domain.Jobs;

namespace Core.Application.Features.Notifications.Commands.RunNotificationOutboxDispatch;

public sealed class RunNotificationOutboxDispatchCommandHandler(
    INotificationOutboxProcessor processor,
    IJobExecutionContextAccessor executionContextAccessor) : IRequestHandler<RunNotificationOutboxDispatchCommand, Result<int>>
{
    private const string Source = "NotificationOutboxDispatch";

    public async Task<Result<int>> Handle(RunNotificationOutboxDispatchCommand request, CancellationToken cancellationToken)
    {
        var context = executionContextAccessor.Current;
        context.Log(JobLogLevel.Information, "Dispatching due notification outbox messages.", source: Source);

        var summary = await processor.ProcessDueAsync(cancellationToken);
        context.Log(JobLogLevel.Information,
            $"Handled {summary.Due} due message(s): {summary.Sent} sent, {summary.Retrying} will retry, {summary.DeadLettered} dead-lettered, {summary.Skipped} skipped.",
            new { summary.Due, summary.Sent, summary.Retrying, summary.DeadLettered, summary.Skipped }, source: Source);
        if (summary.DeadLettered > 0)
            context.Log(JobLogLevel.Warning, $"{summary.DeadLettered} message(s) were dead-lettered in this run.", new { summary.DeadLettered }, source: Source);
        context.ReportProgress(summary.Due, summary.Due, $"{summary.Due} due");

        var purged = await processor.PurgeOldAsync(cancellationToken);
        if (purged > 0)
            context.Log(JobLogLevel.Information, $"Purged {purged} old finished outbox messages.", new { purged }, source: Source);

        return Result<int>.Success(summary.Due);
    }
}
