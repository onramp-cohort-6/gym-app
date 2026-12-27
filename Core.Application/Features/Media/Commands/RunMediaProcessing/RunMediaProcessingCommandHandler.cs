using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Domain.Jobs;

namespace Core.Application.Features.Media.Commands.RunMediaProcessing;

public sealed class RunMediaProcessingCommandHandler(
    IMediaProcessor processor,
    IJobExecutionContextAccessor executionContextAccessor) : IRequestHandler<RunMediaProcessingCommand, Result<int>>
{
    public async Task<Result<int>> Handle(RunMediaProcessingCommand request, CancellationToken cancellationToken)
    {
        var context = executionContextAccessor.Current;
        var summary = await processor.ProcessDueAsync(cancellationToken);
        context.Log(JobLogLevel.Information,
            $"{summary.Due} due image(s): {summary.Ready} ready, {summary.Failed} failed, {summary.Retrying} will retry; {summary.Expired} abandoned upload(s) failed.",
            new { summary.Due, summary.Ready, summary.Failed, summary.Retrying, summary.Expired }, source: "MediaProcessing");
        context.ReportProgress(summary.Due, summary.Due, $"{summary.Due} due");

        return Result<int>.Success(summary.Due);
    }
}
