using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.AccountLogs.Queries.GetMyLogs;

public sealed class GetMyLogsQueryHandler(
    ICallerContextService callerContextService,
    IUserActivityGroupRepository activityGroupRepository) : IRequestHandler<GetMyLogsQuery, Result<GetMyLogsResponse>>
{
    private const int PageSize = 5;

    public async Task<Result<GetMyLogsResponse>> Handle(GetMyLogsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GetMyLogsResponse>.Failure(callerResult.Error);

        var userId = callerResult.Value!.UserId;
        var (groups, hasMore) = await activityGroupRepository.GetPagedAsync(userId, request.ActivityIndex, PageSize, cancellationToken);

        var data = groups.Select(g => new ActivityGroupResponse(
            Id:     g.Id.ToString(),
            Date:   g.Date,
            Events: g.Events
                .OrderBy(e => e.DateTime)
                .Select(e => new ActivityEventResponse(
                    Type:     e.Type,
                    DateTime: e.DateTime,
                    Ticket:   e.Ticket,
                    Status:   e.Status,
                    UserName: e.UserName,
                    UserImg:  e.UserImg,
                    Comment:  e.Comment,
                    Tags:     ParseJsonArray(e.Tags),
                    Files:    ParseJsonArray(e.Files),
                    Assignee: e.Assignee))
                .ToList()))
            .ToList();

        return Result<GetMyLogsResponse>.Success(new GetMyLogsResponse(data, hasMore));
    }

    private static IReadOnlyList<string> ParseJsonArray(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
        catch { return []; }
    }
}
