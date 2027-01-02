using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Queries.ListPartnerRequests;

/// <summary>My train-together requests in one direction (<c>GET /partner-requests</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymTrainTogether)]
public sealed record ListPartnerRequestsQuery(PartnerRequestDirection Direction, string? Cursor, int? Take)
    : IQuery<CursorPage<PartnerRequestDto>>;
