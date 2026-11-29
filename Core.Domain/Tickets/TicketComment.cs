using Core.Domain.Common;

namespace Core.Domain.Tickets;

public sealed class TicketComment : Entity
{
    public Guid TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public Guid AuthorUserId { get; set; }
    public string Body { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
}
