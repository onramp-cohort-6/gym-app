using Core.Domain.Points;

namespace Core.Application.Common.Interfaces;

/// <summary>What to pay a member. <see cref="Points"/> is positive; a double-points window and the daily cap are applied inside.</summary>
/// <param name="CountsTowardCap">True for points earned by a rule: they are cut by the gym's daily cap. Staff awards, challenge bonuses and shop refunds pass false.</param>
/// <param name="AppliesDoubleWindow">True only for the check-in rule: a double-points window doubles check-in points and nothing else (screens 19 and 21: "gym check-ins earn double points").</param>
/// <param name="LastCheckInDate">When set, the member's last check-in date is stored in the same update.</param>
public sealed record PointsEarnRequest(
    Guid WorkspaceId,
    Guid UserId,
    int Points,
    PointReason Reason,
    string IdempotencyKey,
    DateTimeOffset OccurredAt,
    DateOnly LocalDate,
    string? RuleCode = null,
    string? SourceType = null,
    Guid? SourceId = null,
    string? Note = null,
    Guid? AwardedByUserId = null,
    bool CountsTowardCap = true,
    bool AppliesDoubleWindow = false,
    DateOnly? LastCheckInDate = null);

/// <summary>Points taken from a member (for example a shop reservation). <see cref="Points"/> is positive; the ledger row is negative.</summary>
public sealed record PointsSpendRequest(
    Guid WorkspaceId,
    Guid UserId,
    int Points,
    PointReason Reason,
    string IdempotencyKey,
    DateTimeOffset OccurredAt,
    string? SourceType = null,
    Guid? SourceId = null,
    string? Note = null,
    Guid? AwardedByUserId = null);

/// <summary>Points given back (a cancelled or expired shop reservation). <see cref="Points"/> is positive.</summary>
public sealed record PointsRefundRequest(
    Guid WorkspaceId,
    Guid UserId,
    int Points,
    string IdempotencyKey,
    DateTimeOffset OccurredAt,
    string? SourceType = null,
    Guid? SourceId = null,
    string? Note = null);

/// <summary>The ledger row and the member's summary after it. <see cref="WasReplay"/> is true when the idempotency key was already used: nothing was changed.</summary>
public sealed record PointsResult(
    Guid TransactionId, int Points, int? OriginalPoints, decimal? Multiplier, int Balance, int LifetimePoints, int LevelNumber, bool WasReplay);

/// <summary>The stored summary of a member in one gym. All zeros (level 1) when the member has no points row yet.</summary>
public sealed record PointsSummary(int Balance, int LifetimePoints, int LevelNumber, int StreakWeeks);

/// <summary>
/// The only writer of the points ledger and of <c>MemberPoints</c>. One transaction per call: the ledger row (unique
/// idempotency key, so a retry never pays twice) and a one-statement update of the member's summary (balance, lifetime,
/// level, the daily cap counter), so parallel awards cannot pass the cap or spend below zero.
/// </summary>
public interface IPointsLedger
{
    /// <summary>Points of an enabled rule of the gym, or null when the rule is missing, switched off or worth 0.</summary>
    Task<int?> GetRulePointsAsync(Guid workspaceId, string ruleCode, CancellationToken cancellationToken = default);

    /// <summary>The member's stored summary; zeros when there is none yet.</summary>
    Task<PointsSummary> GetSummaryAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Pays points. 422 <c>Points.InvalidAmount</c> for a non-positive amount.</summary>
    Task<Result<PointsResult>> EarnAsync(PointsEarnRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gives spent points back: the balance goes up by exactly the amount, with no double window, no daily cap and no change to
    /// lifetime points or level (a refund is not an earning). 422 <c>Points.InvalidAmount</c> for a non-positive amount.
    /// </summary>
    Task<Result<PointsResult>> RefundAsync(PointsRefundRequest request, CancellationToken cancellationToken = default);

    /// <summary>Takes points. 409 <c>Points.InsufficientBalance</c> when the balance would go below 0; 422 <c>Points.InvalidAmount</c> for a non-positive amount.</summary>
    Task<Result<PointsResult>> SpendAsync(PointsSpendRequest request, CancellationToken cancellationToken = default);
}
