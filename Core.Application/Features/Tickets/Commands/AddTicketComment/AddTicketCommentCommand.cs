using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Tickets.Commands.AddTicketComment;

[RequiresFeature(FeatureRegistry.Keys.Tickets)]
public sealed record AddTicketCommentCommand(Guid TicketId, string Body) : ICommand;
