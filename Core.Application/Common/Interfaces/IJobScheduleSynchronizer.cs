namespace Core.Application.Common.Interfaces;

public interface IJobScheduleSynchronizer
{
    Task SyncAsync(CancellationToken cancellationToken = default);
}
