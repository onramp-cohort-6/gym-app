using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pgvector;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Ai;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class BuddyRepository(CoreDbContext dbContext) : IBuddyRepository
{
    public Task<BuddyProfileRow?> GetOwnProfileAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
        => (from m in dbContext.WorkspaceMemberships.AsNoTracking()
            join p in dbContext.MemberProfiles.AsNoTracking() on m.Id equals p.WorkspaceMembershipId into profiles
            from p in profiles.DefaultIfEmpty()
            join v in dbContext.MemberProfileVectors.AsNoTracking() on new { m.WorkspaceId, m.UserId } equals new { v.WorkspaceId, v.UserId } into vectors
            from v in vectors.DefaultIfEmpty()
            where m.WorkspaceId == workspaceId && m.UserId == userId && m.Status == MembershipStatus.Active && m.IsActive
            select new BuddyProfileRow(
                m.UserId, m.User.FirstName, m.User.LastName, m.User.Username, m.User.ProfilePicUrl,
                p == null ? null : p.Goals, p == null ? null : p.ExperienceLevel, p == null ? null : p.PreferredTimes,
                v == null ? null : v.ProfileHash))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<BuddyProfileRow>> ListCandidatesAsync(
        Guid workspaceId, Guid userId, DateTimeOffset now, DateTimeOffset declinedAfter, int take, CancellationToken cancellationToken = default)
        => (from m in dbContext.WorkspaceMemberships.AsNoTracking()
            join p in dbContext.MemberProfiles.AsNoTracking() on m.Id equals p.WorkspaceMembershipId
            join v in dbContext.MemberProfileVectors.AsNoTracking() on new { m.WorkspaceId, m.UserId } equals new { v.WorkspaceId, v.UserId } into vectors
            from v in vectors.DefaultIfEmpty()
            where m.WorkspaceId == workspaceId && m.Status == MembershipStatus.Active && m.IsActive
                  && m.UserId != userId && p.LookingForPartner
                  && m.User.IsActive && !m.User.IsDeleted
                  && !dbContext.Partnerships.Any(r =>
                      r.WorkspaceId == workspaceId && r.Status == PartnershipState.Active
                      && ((r.UserAId == userId && r.UserBId == m.UserId) || (r.UserBId == userId && r.UserAId == m.UserId)))
                  && !dbContext.TrainTogetherRequests.Any(r =>
                      r.WorkspaceId == workspaceId && r.Status == TrainTogetherStatus.Pending && r.ExpiresAt > now
                      && ((r.RequesterUserId == userId && r.TargetUserId == m.UserId) || (r.RequesterUserId == m.UserId && r.TargetUserId == userId)))
                  && !dbContext.TrainTogetherRequests.Any(r =>
                      r.WorkspaceId == workspaceId && r.Status == TrainTogetherStatus.Declined
                      && r.RequesterUserId == userId && r.TargetUserId == m.UserId && r.RespondedAt > declinedAfter)
                  && !dbContext.BuddySuggestions.Any(s =>
                      s.WorkspaceId == workspaceId && s.UserId == userId && s.SuggestedUserId == m.UserId
                      && s.Status == BuddySuggestionStatus.Dismissed)
            orderby m.JoinedAt descending, m.UserId descending
            select new BuddyProfileRow(
                m.UserId, m.User.FirstName, m.User.LastName, m.User.Username, m.User.ProfilePicUrl,
                p.Goals, p.ExperienceLevel, p.PreferredTimes, v == null ? null : v.ProfileHash))
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<List<BuddySuggestionRow>> ListCurrentAsync(
        Guid workspaceId, Guid userId, DateTimeOffset now, DateTimeOffset declinedAfter, CancellationToken cancellationToken = default)
        => (from s in dbContext.BuddySuggestions.AsNoTracking()
            join m in dbContext.WorkspaceMemberships.AsNoTracking() on s.SuggestedUserId equals m.UserId
            join p in dbContext.MemberProfiles.AsNoTracking() on m.Id equals p.WorkspaceMembershipId into profiles
            from p in profiles.DefaultIfEmpty()
            where s.WorkspaceId == workspaceId && s.UserId == userId && s.Status != BuddySuggestionStatus.Dismissed && s.ExpiresAt > now
                  && m.WorkspaceId == workspaceId && m.Status == MembershipStatus.Active && m.IsActive
                  && m.User.IsActive && !m.User.IsDeleted
                  && p != null && p.LookingForPartner
                  && !dbContext.Partnerships.Any(r =>
                      r.WorkspaceId == workspaceId && r.Status == PartnershipState.Active
                      && ((r.UserAId == userId && r.UserBId == s.SuggestedUserId) || (r.UserBId == userId && r.UserAId == s.SuggestedUserId)))
                  && !dbContext.TrainTogetherRequests.Any(r =>
                      r.WorkspaceId == workspaceId && r.Status == TrainTogetherStatus.Pending && r.ExpiresAt > now
                      && ((r.RequesterUserId == userId && r.TargetUserId == s.SuggestedUserId) || (r.RequesterUserId == s.SuggestedUserId && r.TargetUserId == userId)))
                  && !dbContext.TrainTogetherRequests.Any(r =>
                      r.WorkspaceId == workspaceId && r.Status == TrainTogetherStatus.Declined
                      && r.RequesterUserId == userId && r.TargetUserId == s.SuggestedUserId && r.RespondedAt > declinedAfter)
            orderby s.Score descending, s.Id
            select new BuddySuggestionRow(
                s.Id, s.SuggestedUserId, m.User.FirstName, m.User.LastName, m.User.Username, m.User.ProfilePicUrl,
                p == null ? null : p.Goals, p == null ? null : p.ExperienceLevel, p == null ? null : p.PreferredTimes,
                s.Explanation, s.SharedFactors, s.Status))
            .ToListAsync(cancellationToken);

    public async Task UpsertVectorAsync(
        Guid workspaceId, Guid userId, float[] embedding, string profileHash, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var vector = new Vector(embedding);
        await dbContext.Database.ExecuteSqlAsync($"""
            INSERT INTO "MemberProfileVectors" ("WorkspaceId", "UserId", "Embedding", "ProfileHash", "UpdatedAt")
            VALUES ({workspaceId}, {userId}, {vector}, {profileHash}, {now})
            ON CONFLICT ("WorkspaceId", "UserId") DO UPDATE
            SET "Embedding" = EXCLUDED."Embedding", "ProfileHash" = EXCLUDED."ProfileHash", "UpdatedAt" = EXCLUDED."UpdatedAt"
            """, cancellationToken);
    }

    public async Task<Dictionary<Guid, double>> GetSimilaritiesAsync(
        Guid workspaceId, Guid userId, IReadOnlyCollection<Guid> otherUserIds, CancellationToken cancellationToken = default)
    {
        if (otherUserIds.Count == 0)
            return [];

        // Raw SQL does not get the global query filter, so the gym is filtered on both vectors here.
        var ids = otherUserIds.ToArray();
        var rows = await dbContext.Database.SqlQuery<SimilarityRow>($"""
            SELECT o."UserId" AS "UserId", 1 - (o."Embedding" <=> me."Embedding") AS "Value"
            FROM "MemberProfileVectors" me
            JOIN "MemberProfileVectors" o ON o."WorkspaceId" = me."WorkspaceId"
            WHERE me."WorkspaceId" = {workspaceId} AND me."UserId" = {userId} AND o."UserId" = ANY({ids})
            """).ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.UserId, r => r.Value);
    }

    public async Task<bool> TryReplaceCurrentAsync(
        Guid workspaceId, Guid userId, IReadOnlyList<BuddySuggestion> suggestions, CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                // Dismissed rows stay: they are the memory of "not this person".
                await dbContext.BuddySuggestions
                    .Where(s => s.WorkspaceId == workspaceId && s.UserId == userId && s.Status != BuddySuggestionStatus.Dismissed)
                    .ExecuteDeleteAsync(cancellationToken);
                dbContext.BuddySuggestions.AddRange(suggestions);
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // A parallel run for the same member saved first: its set stands.
                dbContext.ChangeTracker.Clear();
                return false;
            }
        });
    }

    public Task MarkViewedAsync(IReadOnlyCollection<Guid> suggestionIds, CancellationToken cancellationToken = default)
        => dbContext.BuddySuggestions
            .Where(s => suggestionIds.Contains(s.Id) && s.Status == BuddySuggestionStatus.New)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BuddySuggestionStatus.Viewed), cancellationToken);

    public async Task<bool> DismissAsync(Guid workspaceId, Guid userId, Guid suggestionId, CancellationToken cancellationToken = default)
    {
        var own = dbContext.BuddySuggestions.Where(s => s.WorkspaceId == workspaceId && s.UserId == userId && s.Id == suggestionId);
        if (!await own.AnyAsync(cancellationToken))
            return false;

        await own.Where(s => s.Status != BuddySuggestionStatus.Dismissed)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BuddySuggestionStatus.Dismissed), cancellationToken);
        return true;
    }

    public async Task AddUsageAsync(AiUsageLog usage, CancellationToken cancellationToken = default)
    {
        dbContext.AiUsageLogs.Add(usage);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private sealed record SimilarityRow(Guid UserId, double Value);
}
