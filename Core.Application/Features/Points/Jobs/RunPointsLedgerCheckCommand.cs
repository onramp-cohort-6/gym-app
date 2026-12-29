using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Jobs;

namespace Core.Application.Features.Points.Jobs;

/// <summary>
/// Body of the tracked <c>PointsLedgerCheck</c> job (nightly): the stored <c>MemberPoints.Balance</c> must equal the sum of the
/// member's ledger rows. Every difference is written to the run log (ids and numbers only) and the run then fails, so the Jobs page
/// shows it. It changes nothing: a difference is investigated, never patched silently. Returns 0 when everything matches.
/// </summary>
public sealed record RunPointsLedgerCheckCommand : ICommand<int>;

public sealed class RunPointsLedgerCheckCommandHandler(
    IPointsJobRepository jobs,
    IJobExecutionContextAccessor executionContextAccessor) : IRequestHandler<RunPointsLedgerCheckCommand, Result<int>>
{
    private const string Source = "PointsLedgerCheck";

    /// <summary>Most differences written one by one to the log; the total is always reported.</summary>
    public const int MaxLogged = 100;

    public async Task<Result<int>> Handle(RunPointsLedgerCheckCommand request, CancellationToken cancellationToken)
    {
        var log = executionContextAccessor.Current;
        var (rows, total) = await jobs.ListLedgerMismatchesAsync(MaxLogged, cancellationToken);
        foreach (var row in rows)
            log.Log(JobLogLevel.Error, $"Balance {row.Balance} but ledger sum {row.LedgerSum} (difference {row.Balance - row.LedgerSum}).",
                new { row.WorkspaceId, row.UserId, row.Balance, row.LedgerSum }, source: Source);

        if (total == 0)
        {
            log.Log(JobLogLevel.Information, "Every balance equals its ledger sum.", source: Source);
            return Result<int>.Success(0);
        }

        return Result<int>.Failure(Error.Failure("Points.LedgerMismatch", $"{total} member(s) have a balance that differs from their ledger sum."));
    }
}
