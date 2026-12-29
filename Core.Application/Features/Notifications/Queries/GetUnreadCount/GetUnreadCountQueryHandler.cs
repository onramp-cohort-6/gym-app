using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Notifications.Queries.GetUnreadCount;

public sealed class GetUnreadCountQueryHandler(
    ICallerContextService callerContextService,
    INotificationQueryRepository queryRepository) : IRequestHandler<GetUnreadCountQuery, Result<int>>
{
    public async Task<Result<int>> Handle(GetUnreadCountQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<int>.Failure(callerResult.Error);

        var count = await queryRepository.GetUnreadCountAsync(callerResult.Value!.UserId, callerResult.Value!.WorkspaceId, cancellationToken);
        return Result<int>.Success(count);
    }
}
