using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Jobs.Common;
using MediatR;

namespace Core.Application.Features.Jobs.Queries.DescribeCron;

public sealed class DescribeCronQueryHandler(ICallerContextService callerContext, IJobCronService cronService)
    : IRequestHandler<DescribeCronQuery, Result<DescribeCronResponse>>
{
    public async Task<Result<DescribeCronResponse>> Handle(DescribeCronQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContext.GetAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<DescribeCronResponse>.Failure(caller.Error);
        if (!caller.Value!.IsPlatformAdmin)
            return Result<DescribeCronResponse>.Failure(Error.Forbidden("Jobs.SuperAdminOnly", "SuperAdmin access required."));

        var described = cronService.Describe(request.CronExpression, request.TimeZoneId, DateTimeOffset.UtcNow, 5);
        return Result<DescribeCronResponse>.Success(new DescribeCronResponse(
            described.IsValid,
            described.Description,
            described.NextOccurrences.ToList(),
            described.ErrorCode is null ? null : $"{described.ErrorCode}: {described.ErrorMessage}"));
    }
}
