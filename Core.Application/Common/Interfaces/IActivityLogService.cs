namespace Core.Application.Common.Interfaces;

public interface IActivityLogService
{
    Task LogAsync(
        Guid? userId,
        Guid? workspaceId,
        string entityType,
        Guid entityId,
        string action,
        string? metadata = null,
        CancellationToken cancellationToken = default);
}
