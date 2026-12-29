using Core.Application.Common.Paging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Tickets;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class TicketRepository(CoreDbContext db, ILogger<TicketRepository> logger) : ITicketRepository
{
    public async Task<Ticket?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Tickets.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Id={Id}", nameof(TicketRepository), nameof(GetByIdAsync), id);
            throw;
        }
    }

    public async Task<Ticket?> GetByIdWithCommentsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Tickets
                .Include(t => t.Comments)
                .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Id={Id}", nameof(TicketRepository), nameof(GetByIdWithCommentsAsync), id);
            throw;
        }
    }

    public async Task<(List<Ticket> Items, int TotalCount)> GetPagedForUserAsync(
        Guid userId, Guid? workspaceId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = db.Tickets
                .AsNoTracking()
                .Where(t => t.CreatedByUserId == userId || t.AssigneeUserId == userId);

            if (workspaceId is not null)
                query = query.Where(t => t.WorkspaceId == workspaceId);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(t => t.CreatedAt)
                .Skip(PageRequest.SkipFor(page, pageSize))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}, Page={Page}, PageSize={PageSize}", nameof(TicketRepository), nameof(GetPagedForUserAsync), userId, page, pageSize);
            throw;
        }
    }

    public void Add(Ticket ticket)
    {
        try
        {
            db.Tickets.Add(ticket);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. TicketId={TicketId}", nameof(TicketRepository), nameof(Add), ticket.Id);
            throw;
        }
    }

    public void AddComment(TicketComment comment)
    {
        try
        {
            db.TicketComments.Add(comment);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. CommentId={CommentId}", nameof(TicketRepository), nameof(AddComment), comment.Id);
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(TicketRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
