using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetMyJoinRequests;

public sealed class GetMyJoinRequestsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships)
    : IRequestHandler<GetMyJoinRequestsQuery, Result<ListResponse<MyJoinRequestDto>>>
{
    public async Task<Result<ListResponse<MyJoinRequestDto>>> Handle(GetMyJoinRequestsQuery request, CancellationToken cancellationToken)
    {
        var caller = await JoinRequestCaller.GetAsync(callerContextService, cancellationToken);
        if (!caller.IsSuccess)
            return Result<ListResponse<MyJoinRequestDto>>.Failure(caller.Error);

        var rows = await memberships.ListPendingByUserAsync(caller.Value!.UserId, cancellationToken);
        return Result<ListResponse<MyJoinRequestDto>>.Success(new(rows
            .Select(m => JoinRequestMapping.ToDto(
                m,
                string.IsNullOrWhiteSpace(m.Workspace.DisplayName) ? m.Workspace.Name : m.Workspace.DisplayName,
                m.Workspace.LogoUrl))
            .ToList()));
    }
}
