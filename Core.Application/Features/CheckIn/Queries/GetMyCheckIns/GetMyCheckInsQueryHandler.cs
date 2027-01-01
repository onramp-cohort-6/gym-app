using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Queries.GetMyCheckIns;

public sealed class GetMyCheckInsQueryHandler(
    ICallerContextService callerContextService,
    ICheckInRepository checkInRepository) : IRequestHandler<GetMyCheckInsQuery, Result<CursorPage<MyCheckInDto>>>
{
    public async Task<Result<CursorPage<MyCheckInDto>>> Handle(GetMyCheckInsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CursorPage<MyCheckInDto>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        (DateTimeOffset At, Guid Id)? after = null;
        if (!string.IsNullOrEmpty(request.Cursor))
        {
            if (!CursorCodec.TryDecode(request.Cursor, out var at, out var id))
                return Result<CursorPage<MyCheckInDto>>.Failure(Error.Validation("Cursor.Invalid", "The cursor is not valid."));
            after = (at, id);
        }

        var take = CursorPage<MyCheckInDto>.ClampTake(request.Take);

        // One extra row tells whether there is a next page.
        var rows = await checkInRepository.ListAcceptedAsync(caller.UserId, after, take + 1, cancellationToken);
        var page = rows.Take(take).Select(r => new MyCheckInDto(r.Id, r.CheckedInAt, r.PointsEarned)).ToList();
        var nextCursor = rows.Count > take ? CursorCodec.Encode(page[^1].CheckedInAt, page[^1].Id) : null;

        return Result<CursorPage<MyCheckInDto>>.Success(new CursorPage<MyCheckInDto>(page, nextCursor));
    }
}
