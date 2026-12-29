using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Domain.Gyms;
using Core.Domain.Points;
using Core.Infrastructure.Persistence;

namespace Core.Infrastructure.Services;

/// <summary>
/// <see cref="IPointsLedger"/> on PostgreSQL. Reads for settings, rules and windows go through the model with the gym id
/// given explicitly (this service also runs for jobs, where there is no session gym); the writes are raw SQL inside one
/// transaction so each is a single atomic statement.
/// </summary>
public sealed class PointsLedger(CoreDbContext dbContext, IAuthCache cache) : IPointsLedger
{
    public async Task<int?> GetRulePointsAsync(Guid workspaceId, string ruleCode, CancellationToken cancellationToken = default)
    {
        var points = await dbContext.PointRules.IgnoreQueryFilters().AsNoTracking()
            .Where(r => r.WorkspaceId == workspaceId && r.Code == ruleCode && r.IsEnabled)
            .Select(r => (int?)r.Points)
            .FirstOrDefaultAsync(cancellationToken);
        return points is > 0 ? points : null;
    }

    public async Task<PointsSummary> GetSummaryAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
    {
        var row = await dbContext.MemberPoints.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);
        return row is null ? new PointsSummary(0, 0, 1, 0) : new PointsSummary(row.Balance, row.LifetimePoints, row.LevelNumber, row.StreakWeeks);
    }

    public async Task<Result<PointsResult>> EarnAsync(PointsEarnRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Points <= 0)
            return Result<PointsResult>.Failure(Error.Validation("Points.InvalidAmount", "Points to earn must be more than 0."));

        var cap = await dbContext.GymSettings.IgnoreQueryFilters().AsNoTracking()
            .Where(s => s.WorkspaceId == request.WorkspaceId).Select(s => (int?)s.DailyPointCap).FirstOrDefaultAsync(cancellationToken)
            ?? GymSettings.DefaultDailyPointCap;

        // The best double-points window running at that moment, for the check-in rule only (windows of one gym may not overlap, but be safe).
        var window = !request.AppliesDoubleWindow ? null : await dbContext.DoublePointsWindows.IgnoreQueryFilters().AsNoTracking()
            .Where(w => w.WorkspaceId == request.WorkspaceId && w.StartsAt <= request.OccurredAt && w.EndsAt > request.OccurredAt)
            .OrderByDescending(w => w.Multiplier).Select(w => (int?)w.Multiplier).FirstOrDefaultAsync(cancellationToken);
        var multiplier = window is > 1 ? window : null;
        var wanted = request.Points * (multiplier ?? 1);

        // Only points earned by a rule are cut by the daily cap. Challenge prizes (full prize, not added to EarnedToday), staff awards
        // and refunds never are, whatever the caller passes.
        var capped = request.CountsTowardCap && request.Reason == PointReason.Rule;

        Guid? ruleId = null;
        if (request.RuleCode is not null)
            ruleId = await dbContext.PointRules.IgnoreQueryFilters().AsNoTracking()
                .Where(r => r.WorkspaceId == request.WorkspaceId && r.Code == request.RuleCode)
                .Select(r => (Guid?)r.Id).FirstOrDefaultAsync(cancellationToken);

        return await RunInTransactionAsync(async tx =>
        {
            var connection = tx.Connection;
            var transaction = tx.Transaction;

            await EnsureRowAsync(connection, transaction, request.WorkspaceId, request.UserId, cancellationToken);

            // One statement: lock the row, work out how much of the amount fits under the cap for this gym-local day,
            // and add it to balance, lifetime points, level and (for capped awards only) the cap counter. An uncapped
            // award (challenge prize, staff award) never touches the counter or its date, so one dated on another day
            // cannot reopen today's cap. A capped award dated BEFORE the stored day (a correction or a repair) is paid
            // against a fresh cap and leaves the counter alone: totals of past days are not kept.
            await using var update = new NpgsqlCommand("""
                WITH cur AS (
                    SELECT "WorkspaceId", "UserId",
                           (@capped AND "EarnedTodayDate" IS NOT NULL AND @day < "EarnedTodayDate") AS past,
                           CASE WHEN "EarnedTodayDate" = @day THEN "EarnedToday" ELSE 0 END AS e
                    FROM "MemberPoints" WHERE "WorkspaceId" = @w AND "UserId" = @u FOR UPDATE),
                calc AS (
                    SELECT cur.*, CASE WHEN @capped THEN LEAST(@wanted, GREATEST(@cap - (CASE WHEN cur.past THEN 0 ELSE cur.e END), 0)) ELSE @wanted END AS given FROM cur)
                UPDATE "MemberPoints" m SET
                    "Balance" = m."Balance" + calc.given,
                    "LifetimePoints" = m."LifetimePoints" + calc.given,
                    "EarnedToday" = CASE WHEN @capped AND NOT calc.past THEN calc.e + calc.given ELSE m."EarnedToday" END,
                    "EarnedTodayDate" = CASE WHEN @capped AND NOT calc.past THEN @day ELSE m."EarnedTodayDate" END,
                    "LevelNumber" = COALESCE((SELECT MAX(l."LevelNumber") FROM "Levels" l WHERE l."MinLifetimePoints" <= m."LifetimePoints" + calc.given), 1),
                    "LastCheckInDate" = COALESCE(@lastCheckIn, m."LastCheckInDate")
                FROM calc WHERE m."WorkspaceId" = calc."WorkspaceId" AND m."UserId" = calc."UserId"
                RETURNING calc.given, m."Balance", m."LifetimePoints", m."LevelNumber"
                """, connection, transaction);
            update.Parameters.AddWithValue("w", request.WorkspaceId);
            update.Parameters.AddWithValue("u", request.UserId);
            update.Parameters.AddWithValue("day", request.LocalDate);
            update.Parameters.AddWithValue("capped", capped);
            update.Parameters.AddWithValue("wanted", wanted);
            update.Parameters.AddWithValue("cap", cap);
            update.Parameters.Add(new NpgsqlParameter("lastCheckIn", NpgsqlTypes.NpgsqlDbType.Date) { Value = (object?)request.LastCheckInDate ?? DBNull.Value });

            int given, balance, lifetime, level;
            await using (var reader = await update.ExecuteReaderAsync(cancellationToken))
            {
                await reader.ReadAsync(cancellationToken);
                (given, balance, lifetime, level) = (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3));
            }

            var original = given < wanted ? wanted : (int?)null;
            var transactionId = Guid.NewGuid();
            var inserted = await InsertLedgerRowAsync(connection, transaction, transactionId, request.WorkspaceId, request.UserId, given,
                original, multiplier, request.Reason, request.Note, ruleId, request.SourceType, request.SourceId, request.AwardedByUserId,
                request.IdempotencyKey, request.OccurredAt, cancellationToken);

            if (!inserted)
            {
                // This key was paid before: undo the update above and answer with the first result.
                await tx.RollbackAsync(cancellationToken);
                return await ReplayAsync(request.WorkspaceId, request.UserId, request.IdempotencyKey, cancellationToken);
            }

            await tx.CommitAsync(cancellationToken);

            // Earned points change both leaderboards: clear the stored rankings now instead of waiting for the 60 seconds to pass.
            await cache.RemoveAsync([AuthCacheKeys.Leaderboard(request.WorkspaceId, "month"), AuthCacheKeys.Leaderboard(request.WorkspaceId, "all")], cancellationToken);
            return Result<PointsResult>.Success(new PointsResult(transactionId, given, original, multiplier, balance, lifetime, level, WasReplay: false));
        }, cancellationToken);
    }

    public async Task<Result<PointsResult>> RefundAsync(PointsRefundRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Points <= 0)
            return Result<PointsResult>.Failure(Error.Validation("Points.InvalidAmount", "Points to refund must be more than 0."));

        return await RunInTransactionAsync(async tx =>
        {
            var connection = tx.Connection;
            var transaction = tx.Transaction;

            await EnsureRowAsync(connection, transaction, request.WorkspaceId, request.UserId, cancellationToken);

            // Only the spendable balance moves: lifetime points, the level and the daily cap counter stay as they are.
            await using var update = new NpgsqlCommand("""
                UPDATE "MemberPoints" SET "Balance" = "Balance" + @p
                WHERE "WorkspaceId" = @w AND "UserId" = @u
                RETURNING "Balance", "LifetimePoints", "LevelNumber"
                """, connection, transaction);
            update.Parameters.AddWithValue("w", request.WorkspaceId);
            update.Parameters.AddWithValue("u", request.UserId);
            update.Parameters.AddWithValue("p", request.Points);

            int balance, lifetime, level;
            await using (var reader = await update.ExecuteReaderAsync(cancellationToken))
            {
                await reader.ReadAsync(cancellationToken);
                (balance, lifetime, level) = (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2));
            }

            var transactionId = Guid.NewGuid();
            var inserted = await InsertLedgerRowAsync(connection, transaction, transactionId, request.WorkspaceId, request.UserId, request.Points,
                null, null, PointReason.ShopRefund, request.Note, null, request.SourceType, request.SourceId, null,
                request.IdempotencyKey, request.OccurredAt, cancellationToken);
            if (!inserted)
            {
                await tx.RollbackAsync(cancellationToken);
                return await ReplayAsync(request.WorkspaceId, request.UserId, request.IdempotencyKey, cancellationToken);
            }

            await tx.CommitAsync(cancellationToken);
            return Result<PointsResult>.Success(new PointsResult(transactionId, request.Points, null, null, balance, lifetime, level, WasReplay: false));
        }, cancellationToken);
    }

    public async Task<Result<PointsResult>> SpendAsync(PointsSpendRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Points <= 0)
            return Result<PointsResult>.Failure(Error.Validation("Points.InvalidAmount", "Points to spend must be more than 0."));

        return await RunInTransactionAsync(async tx =>
        {
            var connection = tx.Connection;
            var transaction = tx.Transaction;

            // The balance check and the subtraction are one statement: two spends at the same moment cannot both pass.
            await using var update = new NpgsqlCommand("""
                UPDATE "MemberPoints" SET "Balance" = "Balance" - @p
                WHERE "WorkspaceId" = @w AND "UserId" = @u AND "Balance" >= @p
                RETURNING "Balance", "LifetimePoints", "LevelNumber"
                """, connection, transaction);
            update.Parameters.AddWithValue("w", request.WorkspaceId);
            update.Parameters.AddWithValue("u", request.UserId);
            update.Parameters.AddWithValue("p", request.Points);

            int balance, lifetime, level;
            await using (var reader = await update.ExecuteReaderAsync(cancellationToken))
            {
                if (!await reader.ReadAsync(cancellationToken))
                {
                    await reader.CloseAsync();
                    // The same key may already have paid: a retry gets the first answer, not an error.
                    await tx.RollbackAsync(cancellationToken);
                    var replay = await ReplayAsync(request.WorkspaceId, request.UserId, request.IdempotencyKey, cancellationToken);
                    return replay.IsSuccess
                        ? replay
                        : Result<PointsResult>.Failure(Error.Conflict("Points.InsufficientBalance", "Not enough points."));
                }

                (balance, lifetime, level) = (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2));
            }

            var transactionId = Guid.NewGuid();
            var inserted = await InsertLedgerRowAsync(connection, transaction, transactionId, request.WorkspaceId, request.UserId, -request.Points,
                null, null, request.Reason, request.Note, null, request.SourceType, request.SourceId, request.AwardedByUserId,
                request.IdempotencyKey, request.OccurredAt, cancellationToken);
            if (!inserted)
            {
                await tx.RollbackAsync(cancellationToken);
                return await ReplayAsync(request.WorkspaceId, request.UserId, request.IdempotencyKey, cancellationToken);
            }

            await tx.CommitAsync(cancellationToken);
            return Result<PointsResult>.Success(new PointsResult(transactionId, -request.Points, null, null, balance, lifetime, level, WasReplay: false));
        }, cancellationToken);
    }

    /// <summary>
    /// Runs one ledger write in a transaction. With no transaction open it starts its own (inside the retrying execution strategy).
    /// When the caller already has one open on this context (a shop reservation, which must save the spend and the reservation
    /// together), it joins it: nothing is committed here, and the "undo" of a replayed key is a savepoint rollback, so only the
    /// ledger's own statements are undone, never the caller's.
    /// </summary>
    private async Task<Result<PointsResult>> RunInTransactionAsync(
        Func<LedgerTransaction, Task<Result<PointsResult>>> work, CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is { } ambient)
        {
            var savepoint = "ledger_" + Guid.NewGuid().ToString("N");
            await ambient.CreateSavepointAsync(savepoint, cancellationToken);
            return await work(new LedgerTransaction(ambient, savepoint, owned: false));
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            return await work(new LedgerTransaction(tx, savepoint: null, owned: true));
        });
    }

    /// <summary>The transaction a ledger write runs in, owned by the ledger or borrowed from the caller.</summary>
    private sealed class LedgerTransaction(IDbContextTransaction transaction, string? savepoint, bool owned)
    {
        public NpgsqlConnection Connection { get; } = (NpgsqlConnection)transaction.GetDbTransaction().Connection!;
        public NpgsqlTransaction Transaction { get; } = (NpgsqlTransaction)transaction.GetDbTransaction();

        public Task CommitAsync(CancellationToken ct) =>
            owned ? transaction.CommitAsync(ct) : transaction.ReleaseSavepointAsync(savepoint!, ct);

        public Task RollbackAsync(CancellationToken ct) =>
            owned ? transaction.RollbackAsync(ct) : transaction.RollbackToSavepointAsync(savepoint!, ct);
    }

    private static async Task EnsureRowAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid workspaceId, Guid userId, CancellationToken ct)
    {
        await using var insert = new NpgsqlCommand("""
            INSERT INTO "MemberPoints" ("WorkspaceId", "UserId", "Balance", "LifetimePoints", "LevelNumber", "StreakWeeks", "BestStreakWeeks", "EarnedToday")
            VALUES (@w, @u, 0, 0, 1, 0, 0, 0) ON CONFLICT ("WorkspaceId", "UserId") DO NOTHING
            """, connection, transaction);
        insert.Parameters.AddWithValue("w", workspaceId);
        insert.Parameters.AddWithValue("u", userId);
        await insert.ExecuteNonQueryAsync(ct);
    }

    private static async Task<bool> InsertLedgerRowAsync(
        NpgsqlConnection connection, NpgsqlTransaction transaction, Guid id, Guid workspaceId, Guid userId, int points,
        int? originalPoints, decimal? multiplier, PointReason reason, string? note, Guid? ruleId, string? sourceType, Guid? sourceId,
        Guid? awardedBy, string idempotencyKey, DateTimeOffset occurredAt, CancellationToken ct)
    {
        await using var insert = new NpgsqlCommand("""
            INSERT INTO "PointTransactions" ("Id", "WorkspaceId", "UserId", "Points", "OriginalPoints", "Multiplier", "Reason", "Note", "RuleId",
                                             "SourceType", "SourceId", "AwardedByUserId", "IdempotencyKey", "OccurredAt", "CreatedAt")
            VALUES (@id, @w, @u, @points, @orig, @mult, @reason, @note, @rule, @st, @sid, @by, @key, @at, @now)
            ON CONFLICT ("IdempotencyKey") DO NOTHING
            """, connection, transaction);
        insert.Parameters.AddWithValue("id", id);
        insert.Parameters.AddWithValue("w", workspaceId);
        insert.Parameters.AddWithValue("u", userId);
        insert.Parameters.AddWithValue("points", points);
        insert.Parameters.AddWithValue("orig", (object?)originalPoints ?? DBNull.Value);
        insert.Parameters.Add(new NpgsqlParameter("mult", NpgsqlTypes.NpgsqlDbType.Numeric) { Value = (object?)multiplier ?? DBNull.Value });
        insert.Parameters.AddWithValue("reason", reason.ToString());
        insert.Parameters.Add(new NpgsqlParameter("note", NpgsqlTypes.NpgsqlDbType.Varchar) { Value = (object?)note ?? DBNull.Value });
        insert.Parameters.Add(new NpgsqlParameter("rule", NpgsqlTypes.NpgsqlDbType.Uuid) { Value = (object?)ruleId ?? DBNull.Value });
        insert.Parameters.Add(new NpgsqlParameter("st", NpgsqlTypes.NpgsqlDbType.Varchar) { Value = (object?)sourceType ?? DBNull.Value });
        insert.Parameters.Add(new NpgsqlParameter("sid", NpgsqlTypes.NpgsqlDbType.Uuid) { Value = (object?)sourceId ?? DBNull.Value });
        insert.Parameters.Add(new NpgsqlParameter("by", NpgsqlTypes.NpgsqlDbType.Uuid) { Value = (object?)awardedBy ?? DBNull.Value });
        insert.Parameters.AddWithValue("key", idempotencyKey);
        insert.Parameters.AddWithValue("at", occurredAt);
        insert.Parameters.AddWithValue("now", DateTimeOffset.UtcNow);
        return await insert.ExecuteNonQueryAsync(ct) == 1;
    }

    /// <summary>The first result of a key that was already used, with the member's current summary. A key used by someone else is a conflict.</summary>
    private async Task<Result<PointsResult>> ReplayAsync(Guid workspaceId, Guid userId, string idempotencyKey, CancellationToken ct)
    {
        var row = await dbContext.PointTransactions.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(t => t.IdempotencyKey == idempotencyKey, ct);
        if (row is null || row.WorkspaceId != workspaceId || row.UserId != userId)
            return Result<PointsResult>.Failure(Error.Conflict("Points.IdempotencyKeyReused", "This key was used for another request."));

        var summary = await dbContext.MemberPoints.IgnoreQueryFilters().AsNoTracking()
            .FirstAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, ct);
        return Result<PointsResult>.Success(new PointsResult(
            row.Id, row.Points, row.OriginalPoints, row.Multiplier, summary.Balance, summary.LifetimePoints, summary.LevelNumber, WasReplay: true));
    }
}
