namespace Core.Application.Common.Interfaces;

public interface IUserActivityTimelineService
{
    Task RecordAsync(
        Guid userId,
        string type,
        string? ticket,
        int status,
        string? comment,
        string? assignee,
        CancellationToken cancellationToken = default);
}
