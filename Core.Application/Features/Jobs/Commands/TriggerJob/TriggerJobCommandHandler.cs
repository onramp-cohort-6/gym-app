using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Jobs.Common;
using Core.Domain.Jobs;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Jobs.Commands.TriggerJob;

public sealed class TriggerJobCommandHandler(ICallerContextService callerContext, IJobRepository repository,
    IJobScheduler scheduler, ILogger<TriggerJobCommandHandler> logger)
    : IRequestHandler<TriggerJobCommand, Result<TriggerJobResponse>>
{
    public async Task<Result<TriggerJobResponse>> Handle(TriggerJobCommand request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<TriggerJobResponse>.Failure(caller.Error);
        if (!caller.Value!.IsPlatformAdmin)
            return Result<TriggerJobResponse>.Failure(Error.Forbidden("Jobs.SuperAdminOnly", "SuperAdmin access required."));
        var definition = await repository.GetByKeyAsync(request.Key, cancellationToken);
        if (definition is null)
            return Result<TriggerJobResponse>.Failure(Error.NotFound("Jobs.NotFound", "Job not found."));

        var run = new JobRun
        {
            Id = Guid.NewGuid(), JobDefinitionId = definition.Id,
            Status = JobRunStatus.Scheduled, ScheduledAt = DateTimeOffset.UtcNow,
            TriggeredBy = caller.Value.UserId
        };
        await repository.CreateScheduledRunAsync(run, cancellationToken);
        scheduler.Enqueue(definition.Key, run.Id);
        logger.LogInformation("Manual job run queued. Key={Key} RunId={RunId}", definition.Key, run.Id);
        return Result<TriggerJobResponse>.Success(new TriggerJobResponse(run.Id));
    }
}
