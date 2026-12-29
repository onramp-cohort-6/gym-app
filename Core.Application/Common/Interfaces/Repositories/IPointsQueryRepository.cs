using Core.Domain.Points;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Read-only points queries for the session gym. Subject to the tenancy filter: only the session gym is visible.</summary>
public interface IPointsQueryRepository
{
    /// <summary>The member's stored summary, or null when they have no points row yet.</summary>
    Task<MemberPoints?> GetMemberPointsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The six global levels, lowest first.</summary>
    Task<IReadOnlyList<Level>> GetLevelsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gym-local dates with an accepted check-in of the member between two dates, both included, oldest first.</summary>
    Task<IReadOnlyList<DateOnly>> GetAcceptedCheckInDatesAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>The enabled rules among the given codes that pay more than 0, as code and points.</summary>
    Task<IReadOnlyDictionary<string, int>> GetPayingRulesAsync(IReadOnlyCollection<string> codes, CancellationToken cancellationToken = default);

    /// <summary>The double-points window running at that moment, or null.</summary>
    Task<DoublePointsWindow?> GetActiveWindowAsync(DateTimeOffset at, CancellationToken cancellationToken = default);

    /// <summary>
    /// The member's ledger rows, newest first (occurred at, then id). <paramref name="after"/> continues after that position;
    /// <paramref name="earned"/> true keeps only plus rows, false only minus rows, null all. Returns at most <paramref name="take"/> rows.
    /// </summary>
    Task<IReadOnlyList<PointTransactionRow>> GetTransactionsAsync(
        Guid userId, bool? earned, (DateTimeOffset OccurredAt, Guid Id)? after, int take, CancellationToken cancellationToken = default);
}

/// <summary>A ledger row with the code of the rule that paid it (null when no rule did).</summary>
public sealed record PointTransactionRow(PointTransaction Transaction, string? RuleCode);
