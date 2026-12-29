using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.CheckIn.Contracts;
using DomainMethod = Core.Domain.CheckIns.CheckInMethod;
using DomainStatus = Core.Domain.CheckIns.CheckInStatus;

namespace Core.Application.Features.CheckIn.Queries.GetStaffCheckIns;

public sealed class GetStaffCheckInsQueryHandler(
    ICallerContextService callerContextService,
    ICheckInRepository checkInRepository) : IRequestHandler<GetStaffCheckInsQuery, Result<PagedResponse<StaffCheckInDto>>>
{
    public async Task<Result<PagedResponse<StaffCheckInDto>>> Handle(GetStaffCheckInsQuery request, CancellationToken cancellationToken)
    {
        // The caller context also sets the session gym for the tenancy filter.
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<StaffCheckInDto>>.Failure(callerResult.Error);

        if (request.From > request.To)
            return Result<PagedResponse<StaffCheckInDto>>.Failure(Error.Validation("Validation.Failed", "The start date must not be after the end date."));

        var page = PageRequest.From(request.Page, request.PageSize);
        var (items, total) = await checkInRepository.ListForStaffAsync(
            request.From, request.To, request.UserId,
            request.Status is { } s ? Enum.Parse<DomainStatus>(s.ToString()) : null,
            request.Method is { } m ? Enum.Parse<DomainMethod>(m.ToString()) : null,
            page, cancellationToken);

        return Result<PagedResponse<StaffCheckInDto>>.Success(
            PagedResponse<StaffCheckInDto>.Create(items.Select(CheckInMapping.ToStaffDto).ToList(), page, total));
    }
}
