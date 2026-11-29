using Core.Application.Common.Cqrs;

namespace Core.Application.Features.AccountLogs.Queries.GetMyLogs;

public sealed record GetMyLogsQuery(int ActivityIndex = 1) : IQuery<GetMyLogsResponse>;

public sealed record GetMyLogsResponse(
    IReadOnlyList<ActivityGroupResponse> Data,
    bool Loadable);

public sealed record ActivityGroupResponse(
    string Id,
    long Date,
    IReadOnlyList<ActivityEventResponse> Events);

public sealed record ActivityEventResponse(
    string Type,
    long DateTime,
    string? Ticket,
    int Status,
    string? UserName,
    string? UserImg,
    string? Comment,
    IReadOnlyList<string> Tags,
    IReadOnlyList<string> Files,
    string? Assignee);
