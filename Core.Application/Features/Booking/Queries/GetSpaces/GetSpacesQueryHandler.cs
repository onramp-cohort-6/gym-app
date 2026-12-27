using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetSpaces;

public sealed class GetSpacesQueryHandler(ICallerContextService callerContextService, ISpaceRepository spaces)
    : IRequestHandler<GetSpacesQuery, Result<ListResponse<SpaceDto>>>
{
    public async Task<Result<ListResponse<SpaceDto>>> Handle(GetSpacesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ListResponse<SpaceDto>>.Failure(callerResult.Error);

        var rows = await spaces.ListAsync(cancellationToken);
        return Result<ListResponse<SpaceDto>>.Success(new ListResponse<SpaceDto>(rows.Select(s => SpaceFields.ToDto(s, s.Hours)).ToList()));
    }
}
