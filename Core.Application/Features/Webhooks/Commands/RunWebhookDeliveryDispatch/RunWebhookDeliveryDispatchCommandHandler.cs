using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Domain.Jobs;

namespace Core.Application.Features.Webhooks.Commands.RunWebhookDeliveryDispatch;

public sealed class RunWebhookDeliveryDispatchCommandHandler(
    IWebhookDeliveryProcessor processor,
    IJobExecutionContextAccessor executionContextAccessor) : IRequestHandler<RunWebhookDeliveryDispatchCommand, Result<int>>
{
    private const string Source = "WebhookDeliveryDispatch";

    public async Task<Result<int>> Handle(RunWebhookDeliveryDispatchCommand request, CancellationToken cancellationToken)
    {
        var context = executionContextAccessor.Current;
        context.Log(JobLogLevel.Information, "Dispatching due webhook deliveries.", source: Source);

        var summary = await processor.ProcessDueAsync(cancellationToken);
        context.Log(JobLogLevel.Information,
            $"Handled {summary.Due} due delivery(ies): {summary.Succeeded} delivered, {summary.Retrying} will retry, {summary.DeadLettered} dead-lettered, {summary.Skipped} skipped.",
            new { summary.Due, summary.Succeeded, summary.Retrying, summary.DeadLettered, summary.Skipped }, source: Source);
        context.ReportProgress(summary.Due, summary.Due, $"{summary.Due} due");

        var purged = await processor.PurgeOldAsync(cancellationToken);
        if (purged > 0)
            context.Log(JobLogLevel.Information, $"Purged {purged} old finished deliveries.", new { purged }, source: Source);

        return Result<int>.Success(summary.Due);
    }
}
