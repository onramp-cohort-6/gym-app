using Core.Domain.Tickets;

namespace Core.Application.Common.Interfaces.Repositories;

public interface ITicketRepository
{
    Task<Ticket?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Ticket?> GetByIdWithCommentsAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>Tickets created by or assigned to <paramref name="userId"/>. Pass
    /// <paramref name="workspaceId"/> to restrict to a single workspace (the caller's session
    /// workspace for non-platform callers); null keeps the cross-workspace view.</summary>
    Task<(List<Ticket> Items, int TotalCount)> GetPagedForUserAsync(
        Guid userId, Guid? workspaceId, int page, int pageSize, CancellationToken cancellationToken = default);
    void Add(Ticket ticket);
    void AddComment(TicketComment comment);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
