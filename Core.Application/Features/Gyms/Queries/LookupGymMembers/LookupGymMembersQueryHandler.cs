using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Queries.LookupGymMembers;

public sealed class LookupGymMembersQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IGymMemberQueryRepository memberRepository) : IRequestHandler<LookupGymMembersQuery, Result<ListResponse<MemberLookupDto>>>
{
    private const int MaxResults = 20;

    public async Task<Result<ListResponse<MemberLookupDto>>> Handle(LookupGymMembersQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ListResponse<MemberLookupDto>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // Three permissions are enough, so the handler decides; a platform admin holds all of them.
        var allowed = caller.PermissionNames.Contains(PermissionCatalog.Names.UsersRead)
            || caller.PermissionNames.Contains(PermissionCatalog.Names.CheckInManage)
            || caller.PermissionNames.Contains(PermissionCatalog.Names.PaymentsRecord);
        if (!allowed)
            return Result<ListResponse<MemberLookupDto>>.Failure(Error.Forbidden("Permission.Denied", "You cannot look up members."));

        var workspace = await workspaces.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null || !workspace.IsGym)
            return Result<ListResponse<MemberLookupDto>>.Failure(Error.Forbidden("Gym.NotAGym", "This workspace is not a gym."));

        var (items, _) = await memberRepository.ListAsync(
            caller.WorkspaceId, PageRequest.NormalizeSearch(request.Search), MembershipStatus.Active, null,
            PageRequest.From(1, MaxResults), cancellationToken);
        return Result<ListResponse<MemberLookupDto>>.Success(new ListResponse<MemberLookupDto>(
            items.Select(r => new MemberLookupDto(r.UserId, GymMemberMapping.DisplayName(r), r.AvatarUrl, r.MemberNumber)).ToList()));
    }
}
