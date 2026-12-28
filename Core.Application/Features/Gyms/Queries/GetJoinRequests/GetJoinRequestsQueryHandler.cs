using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetJoinRequests;

public sealed class GetJoinRequestsQueryHandler(
    ICallerContextService callerContextService,
    IGymMemberQueryRepository memberRepository) : IRequestHandler<GetJoinRequestsQuery, Result<PagedResponse<JoinRequestRowDto>>>
{
    public async Task<Result<PagedResponse<JoinRequestRowDto>>> Handle(GetJoinRequestsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<JoinRequestRowDto>>.Failure(callerResult.Error);

        if (request.Status is GymMemberStatus.Active or GymMemberStatus.Left)
            return Result<PagedResponse<JoinRequestRowDto>>.Failure(Error.Validation("JoinRequests.StatusInvalid", "Status must be Pending or Rejected."));

        var page = PageRequest.From(request.Page, request.PageSize);
        var status = GymMemberMapping.ToStored(request.Status ?? GymMemberStatus.Pending);
        var (items, total) = await memberRepository.ListJoinRequestsAsync(callerResult.Value!.WorkspaceId, status, page, cancellationToken);

        var rows = items.Select(r => new JoinRequestRowDto(
            r.UserId, GymMemberMapping.DisplayName(r.FirstName, r.LastName, r.Username), r.AvatarUrl, r.RequestedAt,
            GymMemberMapping.ToContract(r.Status), NullIfBlank(r.ReferredByName), r.DecidedAt, NullIfBlank(r.DecidedByName), IsBlocked: false)).ToList();
        return Result<PagedResponse<JoinRequestRowDto>>.Success(PagedResponse<JoinRequestRowDto>.Create(rows, page, total));
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
