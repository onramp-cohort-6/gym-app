using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetBlockedPeople;

public sealed class GetBlockedPeopleQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IGymBlockRepository blocks) : IRequestHandler<GetBlockedPeopleQuery, Result<PagedResponse<BlockedPersonDto>>>
{
    public async Task<Result<PagedResponse<BlockedPersonDto>>> Handle(GetBlockedPeopleQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await GymBlockCaller.GetAsync(callerContextService, workspaces, cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<BlockedPersonDto>>.Failure(callerResult.Error);

        var page = PageRequest.From(request.Page, request.PageSize);
        var (items, total) = await blocks.ListAsync(callerResult.Value!.WorkspaceId, page, cancellationToken);

        var rows = items.Select(r => new BlockedPersonDto(
            r.UserId, GymMemberMapping.DisplayName(r.FirstName, r.LastName, r.Username), r.AvatarUrl, r.BlockedAt,
            string.IsNullOrWhiteSpace(r.BlockedByName) ? null : r.BlockedByName)).ToList();
        return Result<PagedResponse<BlockedPersonDto>>.Success(PagedResponse<BlockedPersonDto>.Create(rows, page, total));
    }
}
