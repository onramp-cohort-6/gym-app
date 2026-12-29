using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking;
using Core.Application.Features.Comeback.Contracts;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Comeback.Queries;

[RequiresFeature(FeatureRegistry.Keys.GymComeback)]
public sealed record GetComebackCasesQuery(int Page, int PageSize, Contracts.ComebackCaseStatus? Status, Guid? RuleId)
    : IQuery<PagedResponse<ComebackCaseDto>>;

public sealed class GetComebackCasesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IGymTimeZoneProvider timeZones,
    IComebackRepository comeback) : IRequestHandler<GetComebackCasesQuery, Result<PagedResponse<ComebackCaseDto>>>
{
    public async Task<Result<PagedResponse<ComebackCaseDto>>> Handle(GetComebackCasesQuery request, CancellationToken cancellationToken)
    {
        var caller = await ComebackGym.CallerAsync(callerContextService, workspaces, cancellationToken);
        if (!caller.IsSuccess)
            return Result<PagedResponse<ComebackCaseDto>>.Failure(caller.Error);
        var zone = await timeZones.GetAsync(caller.Value!.WorkspaceId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<PagedResponse<ComebackCaseDto>>.Failure(zone.Error);

        var page = PageRequest.From(request.Page, request.PageSize);
        var status = request.Status is { } s ? Enum.Parse<Core.Domain.Comeback.ComebackCaseStatus>(s.ToString()) : (Core.Domain.Comeback.ComebackCaseStatus?)null;
        var (rows, total) = await comeback.ListCasesAsync(status, request.RuleId, page, cancellationToken);
        var today = GymTime.Today(DateTimeOffset.UtcNow, zone.Value!);

        var items = rows.Select(r => new ComebackCaseDto(
            r.Case.Id,
            new MemberRef(r.Case.UserId, SessionRules.CoachName(r.FirstName, r.LastName, r.Username), r.AvatarUrl),
            r.RuleName,
            r.Case.DetectedAt,
            r.Case.LastCheckInDate,
            today.DayNumber - r.Case.LastCheckInDate.DayNumber,
            Enum.Parse<Contracts.ComebackCaseStatus>(r.Case.Status.ToString()),
            r.Case.StudyGroup is { } g ? Enum.Parse<StudyGroup>(g.ToString()) : null,
            r.Case.ApprovedByUserId is null ? null : SessionRules.CoachName(r.ApproverFirstName, r.ApproverLastName, r.ApproverUsername),
            r.Case.ApprovedAt,
            r.Case.TrackingEndsAt,
            r.Case.Status == Core.Domain.Comeback.ComebackCaseStatus.Returned)).ToList();

        return Result<PagedResponse<ComebackCaseDto>>.Success(PagedResponse<ComebackCaseDto>.Create(items, page, total));
    }
}
