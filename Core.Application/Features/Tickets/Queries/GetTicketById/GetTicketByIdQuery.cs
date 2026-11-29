using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Domain.Tickets;

namespace Core.Application.Features.Tickets.Queries.GetTicketById;

[RequiresFeature(FeatureRegistry.Keys.Tickets)]
public sealed record GetTicketByIdQuery(Guid TicketId) : IQuery<TicketDetailResponse>;

public sealed record TicketDetailResponse(
    Guid Id,
    string Title,
    TicketStatus Status,
    Guid CreatedByUserId,
    Guid? AssigneeUserId,
    DateTimeOffset CreatedAt,
    IReadOnlyList<TicketCommentResponse> Comments);

public sealed record TicketCommentResponse(Guid Id, Guid AuthorUserId, string Body, DateTimeOffset CreatedAt);
