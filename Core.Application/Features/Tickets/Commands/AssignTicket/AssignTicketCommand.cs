using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Tickets.Commands.AssignTicket;

[RequiresFeature(FeatureRegistry.Keys.Tickets)]
public sealed record AssignTicketCommand(Guid TicketId, Guid AssigneeUserId) : ICommand;
