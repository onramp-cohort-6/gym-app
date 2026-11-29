using Core.Domain.Common;

namespace Core.Domain.Tickets;

public sealed class Ticket : AuditableEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid? AssigneeUserId { get; set; }
    public string Title { get; set; } = null!;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public List<TicketComment> Comments { get; set; } = [];
}
