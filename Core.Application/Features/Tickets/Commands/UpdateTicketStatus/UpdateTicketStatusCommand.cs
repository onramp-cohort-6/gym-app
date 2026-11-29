using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Domain.Tickets;

namespace Core.Application.Features.Tickets.Commands.UpdateTicketStatus;

[RequiresFeature(FeatureRegistry.Keys.Tickets)]
public sealed record UpdateTicketStatusCommand(Guid TicketId, TicketStatus Status) : ICommand;
