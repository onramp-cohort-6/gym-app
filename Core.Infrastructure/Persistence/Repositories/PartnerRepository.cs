using Microsoft.EntityFrameworkCore;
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
}
