using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Queries.ExportMyData;

/// <summary>
/// Caps activity-log/ticket history at <see cref="MaxItemsPerSection"/> so an extremely active
/// account can't turn this into an unbounded query — <c>TotalActivityLogCount</c>/
/// <c>TotalTicketCount</c> report the true total so a truncated export is never silently
/// presented as complete.
/// </summary>
public sealed class ExportMyDataQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IActivityLogRepository activityLogRepository,
    ITicketRepository ticketRepository) : IRequestHandler<ExportMyDataQuery, Result<AccountExportResponse>>
{
    private const int MaxItemsPerSection = 500;

    public async Task<Result<AccountExportResponse>> Handle(ExportMyDataQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<AccountExportResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result<AccountExportResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var (activityItems, activityTotal) = await activityLogRepository.SearchAsync(
            userId: caller.UserId,
            workspaceIds: null,
            entityType: null,
            entityId: null,
            action: null,
            from: null,
            to: null,
            page: 1,
            pageSize: MaxItemsPerSection,
            cancellationToken: cancellationToken);

        // Data export spans every workspace — a person's export isn't limited to their
        // current session workspace.
        var (ticketItems, ticketTotal) = await ticketRepository.GetPagedForUserAsync(
            caller.UserId, workspaceId: null, page: 1, pageSize: MaxItemsPerSection, cancellationToken: cancellationToken);

        var profile = new ProfileExport(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumbers.FirstOrDefault()?.Number,
            user.EmailVerified,
            user.Mfa.IsTotpMfaEnabled,
            user.Gender,
            user.CreatedAt);

        var activityExport = activityItems
            .Select(a => new ActivityLogExport(a.Action, a.EntityType, a.EntityId, a.CreatedAt, a.Metadata))
            .ToList();

        var ticketExport = ticketItems
            .Select(t => new TicketExport(t.Id, t.Title, t.Status.ToString(), t.CreatedAt))
            .ToList();

        return Result<AccountExportResponse>.Success(new AccountExportResponse(
            profile,
            activityExport,
            activityTotal,
            ticketExport,
            ticketTotal,
            DateTimeOffset.UtcNow));
    }
}
