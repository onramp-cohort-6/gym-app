using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Booking.Queries.GetCoaches;

public sealed class GetCoachesQueryHandler(ICallerContextService callerContextService, ICoachRepository coaches)
    : IRequestHandler<GetCoachesQuery, Result<ListResponse<MemberRef>>>
{
    public async Task<Result<ListResponse<MemberRef>>> Handle(GetCoachesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ListResponse<MemberRef>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.PermissionNames.Contains(PermissionCatalog.Names.ServicesManage)
            && !caller.PermissionNames.Contains(PermissionCatalog.Names.AvailabilityManage))
            return Result<ListResponse<MemberRef>>.Failure(CoachAccess.NotAllowed);

        var rows = await coaches.ListCoachesAsync(caller.WorkspaceId, cancellationToken);
        var items = rows.Select(r => new MemberRef(r.UserId, DisplayName(r), r.AvatarUrl))
            .OrderBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.UserId)
            .ToList();
        return Result<ListResponse<MemberRef>>.Success(new ListResponse<MemberRef>(items));
    }

    // Never the email: a coach may list coaches without users.read.
    private static string DisplayName(CoachRow row)
    {
        var name = $"{row.FirstName} {row.LastName}".Trim();
        return name.Length > 0 ? name : row.Username ?? "Coach";
    }
}
