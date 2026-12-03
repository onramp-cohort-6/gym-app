namespace Core.Infrastructure.BackgroundJobs;

public interface IJobRunner
{
    Task ExecuteAsync(Guid definitionId, Func<CancellationToken, Task> job, Guid? runId = null, CancellationToken cancellationToken = default);
}
