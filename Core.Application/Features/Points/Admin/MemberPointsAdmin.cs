using FluentValidation;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;
using Core.Application.Features.Points.Queries.GetMyPointTransactions;
using Core.Domain.Identity;
using DomainReason = Core.Domain.Points.PointReason;
using Core.Domain.Points;

namespace Core.Application.Features.Points.Admin;

/// <summary>
/// A member's points as staff see them (<c>GET /gyms/mine/members/{userId}/points</c>, <c>points.adjust</c>): balance, lifetime points, level
/// and a cursor page of the same ledger rows the member sees. 404 <c>Member.NotFound</c> for a person with no membership row in this gym.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetMemberPointsQuery(Guid UserId, string? Cursor, int? Take) : IQuery<MemberPointsDto>;

public sealed class GetMemberPointsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    IPointsQueryRepository points) : IRequestHandler<GetMemberPointsQuery, Result<MemberPointsDto>>
{
    public async Task<Result<MemberPointsDto>> Handle(GetMemberPointsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<MemberPointsDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (await memberships.GetAsync(request.UserId, caller.WorkspaceId, cancellationToken) is null)
            return Result<MemberPointsDto>.Failure(AdjustMemberPointsCommandHandler.NotFound());

        (DateTimeOffset OccurredAt, Guid Id)? after = null;
        if (!string.IsNullOrEmpty(request.Cursor))
        {
            if (!CursorToken.TryDecode(request.Cursor, out var cursorAt, out var cursorId))
                return Result<MemberPointsDto>.Failure(Error.Validation("Cursor.Invalid", "The cursor is not valid."));
            after = (cursorAt, cursorId);
        }

        var summary = await points.GetMemberPointsAsync(request.UserId, cancellationToken);
        var levels = await points.GetLevelsAsync(cancellationToken);
        var lifetime = summary?.LifetimePoints ?? 0;
        var level = levels.LastOrDefault(l => l.MinLifetimePoints <= lifetime) ?? levels.FirstOrDefault();
        if (level is null)
            return Result<MemberPointsDto>.Failure(Error.Failure("Points.LevelsMissing", "The levels are not set up."));

        var take = CursorPage<PointTransactionDto>.ClampTake(request.Take);
        var rows = await points.GetTransactionsAsync(request.UserId, null, after, take + 1, cancellationToken);
        var page = rows.Take(take).ToList();
        var next = rows.Count > take ? CursorToken.Encode(page[^1].Transaction.OccurredAt, page[^1].Transaction.Id) : null;

        return Result<MemberPointsDto>.Success(new MemberPointsDto(
            summary?.Balance ?? 0, lifetime, level.Name,
            new CursorPage<PointTransactionDto>(page.Select(r => GetMyPointTransactionsQueryHandler.ToDto(r.Transaction, r.RuleCode)).ToList(), next)));
    }
}

/// <summary>
/// Adds or removes points by hand (<c>POST /gyms/mine/members/{userId}/points/adjustments</c>, <c>points.adjust</c>). Plus is a staff award
/// (counts toward lifetime points and level, never cut by the daily cap), minus takes from the balance only. The reason is saved as the
/// ledger note. <see cref="IdempotencyKey"/> (the request header) makes a retry pay once. 404 <c>Member.NotFound</c> (also for a member who
/// left), 409 <c>Points.InsufficientBalance</c>.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record AdjustMemberPointsCommand(Guid UserId, int Points, string Reason, Guid? IdempotencyKey) : ICommand<PointsAdjustmentDto>;

public sealed class AdjustMemberPointsCommandValidator : AbstractValidator<AdjustMemberPointsCommand>
{
    public const int MaxPoints = 100_000;

    public AdjustMemberPointsCommandValidator()
    {
        RuleFor(x => x.Points).NotEqual(0).InclusiveBetween(-MaxPoints, MaxPoints).WithMessage($"Points must be between -{MaxPoints} and {MaxPoints}, and not 0.");
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(PointTransaction.NoteMaxLength);
    }
}

public sealed class AdjustMemberPointsCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    IPointsLedger ledger,
    IActivityLogService activityLogService) : IRequestHandler<AdjustMemberPointsCommand, Result<PointsAdjustmentDto>>
{
    internal static Error NotFound() => Error.NotFound("Member.NotFound", "This person is not a member of your gym.");

    public async Task<Result<PointsAdjustmentDto>> Handle(AdjustMemberPointsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PointsAdjustmentDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var membership = await memberships.GetAsync(request.UserId, caller.WorkspaceId, cancellationToken);
        if (membership is not { Status: MembershipStatus.Active })
            return Result<PointsAdjustmentDto>.Failure(NotFound());

        var now = DateTimeOffset.UtcNow;
        var reason = request.Reason.Trim();
        var key = $"adjust:{caller.WorkspaceId}:{request.UserId}:{request.IdempotencyKey ?? Guid.NewGuid()}";
        var result = request.Points > 0
            ? await ledger.EarnAsync(new PointsEarnRequest(caller.WorkspaceId, request.UserId, request.Points, DomainReason.StaffAward, key, now,
                DateOnly.FromDateTime(now.UtcDateTime), SourceType: "StaffAdjustment", Note: reason, AwardedByUserId: caller.UserId, CountsTowardCap: false), cancellationToken)
            : await ledger.SpendAsync(new PointsSpendRequest(caller.WorkspaceId, request.UserId, -request.Points, DomainReason.StaffAward, key, now,
                SourceType: "StaffAdjustment", Note: reason, AwardedByUserId: caller.UserId), cancellationToken);
        if (!result.IsSuccess)
            return Result<PointsAdjustmentDto>.Failure(result.Error);

        if (!result.Value!.WasReplay)
            await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "MemberPoints", request.UserId, "Adjusted",
                System.Text.Json.JsonSerializer.Serialize(new { request.Points, transactionId = result.Value.TransactionId }), cancellationToken);
        return Result<PointsAdjustmentDto>.Success(new PointsAdjustmentDto(result.Value.TransactionId, result.Value.Balance));
    }
}
