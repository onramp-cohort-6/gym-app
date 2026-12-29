using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Booking.Queries.GetServices;

public sealed class GetServicesQueryHandler(
    ICallerContextService callerContextService,
    IGymServiceRepository serviceRepository,
    IGymTimeZoneProvider timeZoneProvider) : IRequestHandler<GetServicesQuery, Result<CursorPage<ServiceListItemDto>>>
{
    public async Task<Result<CursorPage<ServiceListItemDto>>> Handle(GetServicesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CursorPage<ServiceListItemDto>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var now = DateTimeOffset.UtcNow;
        // Without a time zone the list still works; only the day filter needs one.
        var zone = await timeZoneProvider.GetAsync(caller.WorkspaceId, cancellationToken);
        (DateTimeOffset Start, DateTimeOffset End)? day = null;
        if (request.Date is { } date)
        {
            if (!zone.IsSuccess)
                return Result<CursorPage<ServiceListItemDto>>.Failure(zone.Error);

            var (start, end) = GymTime.LocalDayRangeUtc(date, zone.Value!);
            day = (start > now ? start : now, end);
        }

        ServiceCursor? after = null;
        if (!string.IsNullOrEmpty(request.Cursor) && CursorCodec.TryDecode(request.Cursor, out var createdAt, out var id))
            after = new ServiceCursor(createdAt, id);

        var take = CursorPage<ServiceListItemDto>.ClampTake(request.Take);
        // One extra row tells whether another page follows.
        var rows = await serviceRepository.ListAsync(
            new ServiceListFilter(
                caller.PermissionNames.Contains(PermissionCatalog.Names.ServicesManage),
                request.Kind is { } kind ? ServiceMapping.ToDomain(kind) : null,
                day?.Start,
                day?.End,
                after,
                take + 1),
            cancellationToken);

        var page = rows.Take(take).ToList();
        var upcoming = (await serviceRepository.ListUpcomingSessionsAsync(page.Select(s => s.Id).ToList(), now, cancellationToken))
            .ToLookup(s => s.ServiceId);

        var items = page.Select(s => ServiceMapping.ToListItem(s, [.. upcoming[s.Id]], zone.IsSuccess ? zone.Value : null, day)).ToList();
        var next = rows.Count > take ? CursorCodec.Encode(page[^1].CreatedAt, page[^1].Id) : null;
        return Result<CursorPage<ServiceListItemDto>>.Success(new CursorPage<ServiceListItemDto>(items, next));
    }
}
