namespace Core.Application.Common.Interfaces;

public interface IJobScheduler
{
    void Enqueue(string key, Guid runId);
}
