using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Tickets.Commands.CreateTicket;

[RequiresFeature(FeatureRegistry.Keys.Tickets)]
public sealed record CreateTicketCommand(string Title) : ICommand<Guid>;
