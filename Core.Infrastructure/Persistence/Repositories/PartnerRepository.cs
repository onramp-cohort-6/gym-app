using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class PartnerRepository(CoreDbContext dbContext) : IPartnerRepository
{
    public Task<List<PartnerCandidateRow>> ListCandidatesAsync(
        Guid workspaceId, Guid callerUserId, string? search, string? goal, ExperienceLevel? level,
        (DateTimeOffset JoinedAt, Guid UserId)? before, int take, CancellationToken cancellationToken = default)
    {
        var query = from m in dbContext.WorkspaceMemberships.AsNoTracking()
                    join p in dbContext.MemberProfiles.AsNoTracking() on m.Id equals p.WorkspaceMembershipId
                    where m.WorkspaceId == workspaceId && m.Status == MembershipStatus.Active && m.IsActive
                          && m.UserId != callerUserId && p.LookingForPartner
                          && m.User.IsActive && !m.User.IsDeleted
                    select new { m, p };

        // People I already train with have nothing to request.
        query = query.Where(x => !dbContext.Partnerships.Any(r =>
            r.WorkspaceId == workspaceId && r.Status == PartnershipState.Active
            && ((r.UserAId == callerUserId && r.UserBId == x.m.UserId) || (r.UserBId == callerUserId && r.UserAId == x.m.UserId))));

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(x =>
                (x.m.User.FirstName != null && EF.Functions.ILike(x.m.User.FirstName, pattern, "\\"))
                || (x.m.User.LastName != null && EF.Functions.ILike(x.m.User.LastName, pattern, "\\"))
                || (x.m.User.FirstName != null && x.m.User.LastName != null && EF.Functions.ILike(x.m.User.FirstName + " " + x.m.User.LastName, pattern, "\\"))
                || (x.m.User.Username != null && EF.Functions.ILike(x.m.User.Username, pattern, "\\")));
        }

        if (goal is not null)
        {
            var pattern = SearchPattern.Contains(goal);
            query = query.Where(x => x.p.Goals != null && EF.Functions.ILike(x.p.Goals, pattern, "\\"));
        }

        if (level is not null)
            query = query.Where(x => x.p.ExperienceLevel == level);

        if (before is { } b)
            query = query.Where(x => x.m.JoinedAt < b.JoinedAt || (x.m.JoinedAt == b.JoinedAt && x.m.UserId.CompareTo(b.UserId) < 0));

        return query
            .OrderByDescending(x => x.m.JoinedAt).ThenByDescending(x => x.m.UserId)
            .Take(take)
            .Select(x => new PartnerCandidateRow(
                x.m.UserId, x.m.User.FirstName, x.m.User.LastName, x.m.User.Username, x.m.User.ProfilePicUrl,
                x.p.Goals, x.p.ExperienceLevel, x.p.PreferredTimes, x.m.JoinedAt))
            .ToListAsync(cancellationToken);
    }

    public Task<List<PartnerRequestLink>> GetLinksAsync(Guid callerUserId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
        => dbContext.TrainTogetherRequests.AsNoTracking()
            .Where(r =>
                (r.Status == TrainTogetherStatus.Pending
                 && ((r.RequesterUserId == callerUserId && userIds.Contains(r.TargetUserId))
                     || (r.TargetUserId == callerUserId && userIds.Contains(r.RequesterUserId))))
                || (r.Status == TrainTogetherStatus.Declined && r.RequesterUserId == callerUserId && userIds.Contains(r.TargetUserId)))
            .Select(r => new PartnerRequestLink(r.RequesterUserId, r.TargetUserId, r.Status, r.ExpiresAt, r.RespondedAt))
            .ToListAsync(cancellationToken);

    public Task<PartnerTargetRow?> GetTargetAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
        => (from m in dbContext.WorkspaceMemberships.AsNoTracking()
            join p in dbContext.MemberProfiles.AsNoTracking() on m.Id equals p.WorkspaceMembershipId into profiles
            from p in profiles.DefaultIfEmpty()
            where m.WorkspaceId == workspaceId && m.UserId == userId && m.Status == MembershipStatus.Active && m.IsActive
                  && m.User.IsActive && !m.User.IsDeleted
            select new PartnerTargetRow(m.UserId, p != null && p.LookingForPartner))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasActivePartnershipAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken = default)
    {
        var (a, b) = Partnership.OrderedPair(userId, otherUserId);
        return dbContext.Partnerships.AsNoTracking()
            .AnyAsync(p => p.UserAId == a && p.UserBId == b && p.Status == PartnershipState.Active, cancellationToken);
    }

    public Task<List<TrainTogetherRequest>> GetPendingBetweenAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken = default)
        => dbContext.TrainTogetherRequests
            .Where(r => r.Status == TrainTogetherStatus.Pending
                        && ((r.RequesterUserId == userId && r.TargetUserId == otherUserId)
                            || (r.RequesterUserId == otherUserId && r.TargetUserId == userId)))
            .ToListAsync(cancellationToken);

    public async Task<DateTimeOffset?> GetLastDeclinedAtAsync(Guid requesterUserId, Guid targetUserId, CancellationToken cancellationToken = default)
        => await dbContext.TrainTogetherRequests.AsNoTracking()
            .Where(r => r.RequesterUserId == requesterUserId && r.TargetUserId == targetUserId && r.Status == TrainTogetherStatus.Declined)
            .MaxAsync(r => r.RespondedAt, cancellationToken);

    public void Add(TrainTogetherRequest request) => dbContext.TrainTogetherRequests.Add(request);

    public Task<List<PartnerRequestRow>> ListRequestsAsync(
        Guid workspaceId, Guid callerUserId, bool outgoing, DateTimeOffset now,
        (DateTimeOffset CreatedAt, Guid Id)? before, int take, CancellationToken cancellationToken = default)
    {
        var query = from r in dbContext.TrainTogetherRequests.AsNoTracking()
                    where outgoing ? r.RequesterUserId == callerUserId : r.TargetUserId == callerUserId
                    join u in dbContext.Users.AsNoTracking() on (outgoing ? r.TargetUserId : r.RequesterUserId) equals u.Id
                    where r.Status != TrainTogetherStatus.Pending || r.ExpiresAt <= now
                          || (u.IsActive && !u.IsDeleted && dbContext.WorkspaceMemberships.Any(m =>
                              m.WorkspaceId == workspaceId && m.UserId == u.Id && m.Status == MembershipStatus.Active && m.IsActive))
                    select new { r, u };

        if (before is { } b)
            query = query.Where(x => x.r.CreatedAt < b.CreatedAt || (x.r.CreatedAt == b.CreatedAt && x.r.Id.CompareTo(b.Id) < 0));

        return query
            .OrderByDescending(x => x.r.CreatedAt).ThenByDescending(x => x.r.Id)
            .Take(take)
            .Select(x => new PartnerRequestRow(
                x.r.Id, x.u.Id, x.u.FirstName, x.u.LastName, x.u.Username, x.u.ProfilePicUrl, x.r.Message,
                x.r.SuggestedTime, x.r.Status, x.r.CreatedAt, x.r.ExpiresAt,
                dbContext.TrainTogetherRequests
                    .Where(d => d.RequesterUserId == x.r.RequesterUserId && d.TargetUserId == x.r.TargetUserId
                                && d.Status == TrainTogetherStatus.Declined)
                    .Max(d => d.RespondedAt)))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TrySaveRequestAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            foreach (var entry in dbContext.ChangeTracker.Entries<TrainTogetherRequest>().Where(e => e.State == EntityState.Added))
                entry.State = EntityState.Detached;
            return false;
        }
    }

    public Task<TrainTogetherRequest?> GetRequestAsync(Guid requestId, CancellationToken cancellationToken = default)
        => dbContext.TrainTogetherRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);

    public async Task<bool> TryAnswerAsync(Guid requestId, TrainTogetherStatus status, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        DateTimeOffset? respondedAt = status is TrainTogetherStatus.Accepted or TrainTogetherStatus.Declined ? now : null;
        var changed = await dbContext.TrainTogetherRequests
            .Where(r => r.Id == requestId && r.Status == TrainTogetherStatus.Pending && r.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, status)
                .SetProperty(r => r.RespondedAt, respondedAt)
                .SetProperty(r => r.UpdatedAt, now), cancellationToken);
        return changed == 1;
    }

    public Task MarkExpiredAsync(Guid requestId, DateTimeOffset now, CancellationToken cancellationToken = default)
        => dbContext.TrainTogetherRequests
            .Where(r => r.Id == requestId && r.Status == TrainTogetherStatus.Pending && r.ExpiresAt <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, TrainTogetherStatus.Expired).SetProperty(r => r.UpdatedAt, now), cancellationToken);

    public async Task<Partnership?> TryAcceptAsync(TrainTogetherRequest request, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            // The conditional update decides a race with a decline, a cancel or the expiry: only one of them changes the row.
            if (!await TryAnswerAsync(request.Id, TrainTogetherStatus.Accepted, now, cancellationToken))
                return null;

            var (a, b) = Partnership.OrderedPair(request.RequesterUserId, request.TargetUserId);
            var conversation = new Conversation
            {
                Id = Guid.NewGuid(),
                WorkspaceId = request.WorkspaceId,
                Type = ConversationType.Direct,
                DirectKey = Conversation.DirectKeyFor(a, b),
                Status = ConversationStatus.Open,
            };
            var partnership = new Partnership
            {
                Id = Guid.NewGuid(),
                WorkspaceId = request.WorkspaceId,
                RequestId = request.Id,
                UserAId = a,
                UserBId = b,
                ConversationId = conversation.Id,
                Status = PartnershipState.Active,
                StartedAt = now,
            };
            dbContext.Conversations.Add(conversation);
            foreach (var userId in new[] { a, b })
                dbContext.ConversationParticipants.Add(new ConversationParticipant
                {
                    ConversationId = conversation.Id, UserId = userId, WorkspaceId = request.WorkspaceId, JoinedAt = now,
                });
            dbContext.Partnerships.Add(partnership);

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // The pair already trains together (or its chat exists): the transaction is dropped, so the request stays Pending.
                dbContext.ChangeTracker.Clear();
                return null;
            }

            await transaction.CommitAsync(cancellationToken);
            return partnership;
        });
    }

    public Task<Partnership?> GetPartnershipAsync(Guid partnershipId, CancellationToken cancellationToken = default)
        => dbContext.Partnerships.AsNoTracking().FirstOrDefaultAsync(p => p.Id == partnershipId, cancellationToken);

    public Task<List<PartnershipRow>> ListPartnershipsAsync(Guid userId, CancellationToken cancellationToken = default)
        => (from p in dbContext.Partnerships.AsNoTracking()
            where p.UserAId == userId || p.UserBId == userId
            join u in dbContext.Users.AsNoTracking() on (p.UserAId == userId ? p.UserBId : p.UserAId) equals u.Id
            orderby p.Status ascending, p.StartedAt descending, p.Id descending
            select new PartnershipRow(
                p.Id, u.Id, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl,
                p.Status, p.StartedAt, p.EndedAt, p.ConversationId))
            .ToListAsync(cancellationToken);

    public async Task<bool> TryEndAsync(Partnership partnership, Guid endedByUserId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            // The conditional update decides a race between the two partners: only one of them changes the row.
            var changed = await dbContext.Partnerships
                .Where(p => p.Id == partnership.Id && p.Status == PartnershipState.Active)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Status, PartnershipState.Ended)
                    .SetProperty(p => p.EndedAt, now)
                    .SetProperty(p => p.EndedByUserId, endedByUserId)
                    .SetProperty(p => p.UpdatedAt, now), cancellationToken);
            if (changed != 1)
                return false;

            await dbContext.Conversations
                .Where(c => c.Id == partnership.ConversationId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(c => c.Status, ConversationStatus.ReadOnly)
                    .SetProperty(c => c.ClosedAt, now)
                    .SetProperty(c => c.UpdatedAt, now), cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return true;
        });
    }
}
