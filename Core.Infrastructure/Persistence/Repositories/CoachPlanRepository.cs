using Core.Application.Features.Ai.Coach;
using Core.Domain.Ai;
using Core.Domain.Bookings;
using Microsoft.EntityFrameworkCore;

namespace Core.Infrastructure.Persistence.Repositories;

/// <inheritdoc />
public sealed class CoachPlanRepository(CoreDbContext dbContext) : ICoachPlanRepository
{
    public async Task AddAsync(CoachPlan plan, IReadOnlyList<CoachPlanItem> items, CancellationToken cancellationToken = default)
    {
        dbContext.CoachPlans.Add(plan);
        dbContext.CoachPlanItems.AddRange(items);
        // One SaveChanges is one transaction: a plan never exists without its items.
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<CoachPlanRecord?> GetAsync(Guid planId, Guid userId, CancellationToken cancellationToken = default)
    {
        var plan = await dbContext.CoachPlans.AsNoTracking()
            .Where(p => p.Id == planId && p.UserId == userId)
            .Select(p => new { p.Id, p.Status, p.Goal, p.Summary })
            .FirstOrDefaultAsync(cancellationToken);
        if (plan is null)
            return null;

        var items = await (
            from item in dbContext.CoachPlanItems.AsNoTracking()
            where item.PlanId == planId
            join service in dbContext.Services on item.ServiceId equals (Guid?)service.Id into services
            from service in services.DefaultIfEmpty()
            join session in dbContext.Sessions on item.SessionId equals (Guid?)session.Id into sessions
            from session in sessions.DefaultIfEmpty()
            join coach in dbContext.Users on session.CoachUserId equals (Guid?)coach.Id into coaches
            from coach in coaches.DefaultIfEmpty()
            orderby item.SortOrder
            select new CoachPlanItemRecord(
                item.Id, item.SortOrder, item.Note, item.ServiceId, service.Name, item.SessionId, (DateTimeOffset?)session.StartsAt,
                coach.FirstName, coach.LastName, coach.Username, service.Price, service.RequiresApproval, item.BookingId))
            .ToListAsync(cancellationToken);

        return new CoachPlanRecord(plan.Id, plan.Status, plan.Goal, plan.Summary, items);
    }

    public async Task<bool> TryMoveAsync(
        Guid planId, Guid userId, CoachPlanState from, CoachPlanState to, CancellationToken cancellationToken = default) =>
        await dbContext.CoachPlans
            .Where(p => p.Id == planId && p.UserId == userId && p.Status == from)
            .ExecuteUpdateAsync(u => u.SetProperty(p => p.Status, to), cancellationToken) == 1;

    public async Task<bool> TrySetBookingAsync(Guid itemId, Guid bookingId, CancellationToken cancellationToken = default) =>
        await dbContext.CoachPlanItems
            .Where(i => i.Id == itemId && i.BookingId == null)
            .ExecuteUpdateAsync(u => u.SetProperty(i => i.BookingId, (Guid?)bookingId), cancellationToken) == 1;

    public async Task<IReadOnlyDictionary<Guid, BookingStatus>> GetBookingStatusesAsync(
        IReadOnlyCollection<Guid> bookingIds, CancellationToken cancellationToken = default) =>
        await dbContext.Bookings.AsNoTracking().Where(b => bookingIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Status, cancellationToken);
}
