using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetGymMembers;

public sealed class GetGymMembersQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IGymMemberQueryRepository memberRepository) : IRequestHandler<GetGymMembersQuery, Result<PagedResponse<GymMemberRowDto>>>
{
    public async Task<Result<PagedResponse<GymMemberRowDto>>> Handle(GetGymMembersQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<GymMemberRowDto>>.Failure(callerResult.Error);

        // users.read survives in a Personal workspace, so the gym check is separate.
        var workspace = await workspaces.GetByIdAsync(callerResult.Value!.WorkspaceId, cancellationToken);
        if (workspace is null || !workspace.IsGym)
            return Result<PagedResponse<GymMemberRowDto>>.Failure(Error.Forbidden("Gym.NotAGym", "This workspace is not a gym."));

        var page = PageRequest.From(request.Page, request.PageSize);
        var status = GymMemberMapping.ToStored(request.Status ?? GymMemberStatus.Active);
        var role = string.IsNullOrWhiteSpace(request.Role) ? null : request.Role.Trim();

        var (items, total) = await memberRepository.ListAsync(
            callerResult.Value!.WorkspaceId, PageRequest.NormalizeSearch(request.Search), status, role, page, cancellationToken);

        return Result<PagedResponse<GymMemberRowDto>>.Success(
            PagedResponse<GymMemberRowDto>.Create(items.Select(GymMemberMapping.ToRow).ToList(), page, total));
    }
}
