namespace Core.Application.Features.ActivityLog.Queries.GetActivityLog;

public sealed record ActivityLogRowResponse(
    Guid Id,
    Guid? UserId,
    string? ActorEmail,
    string? ActorDisplayName,
    Guid? WorkspaceId,
    string EntityType,
    Guid EntityId,
    string Action,
    string? IpAddress,
    string? UserAgent,
    string? Metadata,
    DateTimeOffset CreatedAt);

public sealed record PagedActivityLogResponse(
    IReadOnlyList<ActivityLogRowResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
