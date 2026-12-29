using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.CheckIns;
using Core.Domain.Comeback;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class ComebackRepository(CoreDbContext dbContext, ITenantScope tenantScope) : IComebackRepository
{
    public Task<List<ComebackRule>> ListRulesAsync(CancellationToken cancellationToken = default) =>
        dbContext.ComebackRules.AsNoTracking().OrderBy(r => r.Name).ThenBy(r => r.Id).ToListAsync(cancellationToken);

    public Task<ComebackRule?> GetRuleAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ComebackRules.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public void Add(ComebackRule rule) => dbContext.ComebackRules.Add(rule);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);

    public async Task<(List<ComebackCaseRow> Items, int TotalCount)> ListCasesAsync(
        ComebackCaseStatus? status, Guid? ruleId, PageRequest page, CancellationToken cancellationToken = default)
    {
        var cases = dbContext.ComebackCases.AsNoTracking();
        if (status is { } s)
            cases = cases.Where(c => c.Status == s);
        if (ruleId is { } r)
            cases = cases.Where(c => c.RuleId == r);

        var total = await cases.CountAsync(cancellationToken);
        var items = await (
                from c in cases.OrderByDescending(c => c.DetectedAt).ThenByDescending(c => c.Id).Skip(page.Skip).Take(page.PageSize)
                join rule in dbContext.ComebackRules on c.RuleId equals rule.Id
                join user in dbContext.Users on c.UserId equals user.Id
                from approver in dbContext.Users.Where(u => u.Id == c.ApprovedByUserId).DefaultIfEmpty()
                orderby c.DetectedAt descending, c.Id descending
                select new ComebackCaseRow(c, rule.Name, user.FirstName, user.LastName, user.Username, user.ProfilePicUrl,
                    approver!.FirstName, approver.LastName, approver.Username))
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<List<InactiveMember>> ListInactiveMembersAsync(Guid workspaceId, DateOnly onOrBefore, CancellationToken cancellationToken = default) =>
        dbContext.CheckIns.AsNoTracking()
            .Where(c => c.Status == CheckInStatus.Accepted
                && dbContext.WorkspaceMemberships.Any(m => m.WorkspaceId == workspaceId && m.UserId == c.UserId
                    && m.Status == MembershipStatus.Active && m.IsActive && m.RoleId == GymRoles.MemberId && m.User.IsActive)
                && !dbContext.ComebackCases.Any(x => x.UserId == c.UserId && ComebackCase.Open.Contains(x.Status)))
            .GroupBy(c => c.UserId)
            .Select(g => new { UserId = g.Key, Last = g.Max(c => c.LocalDate) })
            .Where(x => x.Last <= onOrBefore)
            .Select(x => new InactiveMember(x.UserId, x.Last))
            .ToListAsync(cancellationToken);

    public async Task<ILookup<Guid, DateOnly>> ListCheckInDaysAsync(
        IReadOnlyCollection<Guid> userIds, DateOnly from, CancellationToken cancellationToken = default)
    {
        var days = await dbContext.CheckIns.AsNoTracking()
            .Where(c => c.Status == CheckInStatus.Accepted && userIds.Contains(c.UserId) && c.LocalDate >= from)
            .Select(c => new { c.UserId, c.LocalDate })
            .ToListAsync(cancellationToken);
        return days.ToLookup(d => d.UserId, d => d.LocalDate);
    }

    public Task<Dictionary<Guid, DateTimeOffset>> ListLastDetectionsAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default) =>
        dbContext.ComebackCases.AsNoTracking()
            .Where(c => userIds.Contains(c.UserId))
            .GroupBy(c => c.UserId)
            .Select(g => new { g.Key, Last = g.Max(c => c.DetectedAt) })
            .ToDictionaryAsync(x => x.Key, x => x.Last, cancellationToken);

    public async Task<bool> TryAddCaseAsync(ComebackCase comebackCase, CancellationToken cancellationToken = default)
    {
        dbContext.ComebackCases.Add(comebackCase);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(comebackCase).State = EntityState.Detached;
            return false;
        }
    }

    public Task<int> ClosePendingReturnsAsync(CancellationToken cancellationToken = default) =>
        dbContext.ComebackCases
            .Where(c => c.Status == ComebackCaseStatus.PendingApproval
                && dbContext.CheckIns.Any(i => i.UserId == c.UserId && i.Status == CheckInStatus.Accepted && i.CheckedInAt > c.DetectedAt))
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Status, ComebackCaseStatus.Returned)
                .SetProperty(c => c.ReturnCheckInId, c => dbContext.CheckIns
                    .Where(i => i.UserId == c.UserId && i.Status == CheckInStatus.Accepted && i.CheckedInAt > c.DetectedAt)
                    .OrderBy(i => i.CheckedInAt).Select(i => (Guid?)i.Id).FirstOrDefault()), cancellationToken);

    public async Task<List<Guid>> ListGymsWithRulesAsync(CancellationToken cancellationToken = default)
    {
        using (tenantScope.Bypass("comeback scan: which gyms have a rule"))
        {
            return await dbContext.ComebackRules.AsNoTracking()
                .Where(r => r.IsEnabled)
                .Join(dbContext.Workspaces.Where(w => w.Kind == WorkspaceKind.Managed && w.IsActive && !w.IsSuspended && w.TimeZone != null),
                    r => r.WorkspaceId, w => w.Id, (r, w) => w.Id)
                .Distinct().ToListAsync(cancellationToken);
        }
    }
}
