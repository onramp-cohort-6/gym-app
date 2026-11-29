using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Domain.Tickets;

namespace Core.Application.Features.Tickets.Queries.GetMyTickets;

[RequiresFeature(FeatureRegistry.Keys.Tickets)]
public sealed record GetMyTicketsQuery(int Page = 1, int PageSize = 20) : IQuery<GetMyTicketsResponse>;

public sealed record GetMyTicketsResponse(IReadOnlyList<TicketSummaryResponse> Items, int TotalCount, int Page, int PageSize);

public sealed record TicketSummaryResponse(
    Guid Id,
    string Title,
    TicketStatus Status,
    Guid CreatedByUserId,
    Guid? AssigneeUserId,
    DateTimeOffset CreatedAt);
