using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Domain.Jobs;
using MediatR;

namespace Core.Application.Features.Jobs.Commands.RunSampleHeartbeat;

public sealed class RunSampleHeartbeatCommandHandler(
    IJobExecutionContextAccessor executionContextAccessor) : IRequestHandler<RunSampleHeartbeatCommand, Result<int>>
{
    private const int Steps = 5;
    private const string Source = "SampleHeartbeat";

    public async Task<Result<int>> Handle(RunSampleHeartbeatCommand request, CancellationToken cancellationToken)
    {
        var context = executionContextAccessor.Current;
        context.Log(JobLogLevel.Information, "Heartbeat started.", new { steps = Steps }, source: Source);

        for (var step = 1; step <= Steps; step++)
        {
            await Task.Delay(100, cancellationToken);
            context.Log(JobLogLevel.Debug, $"Heartbeat step {step} of {Steps}.", new { step, at = DateTimeOffset.UtcNow }, source: Source);
            context.ReportProgress(step, Steps, $"Step {step}/{Steps}");
        }

        context.Log(JobLogLevel.Information, "Heartbeat finished.", source: Source);
        return Result<int>.Success(Steps);
    }
}
