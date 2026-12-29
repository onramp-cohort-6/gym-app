using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Chat.Queries.SearchPartners;

/// <summary>
/// Members of my gym who are looking for a partner (<c>GET /partners/search</c>). <paramref name="Time"/> is a gym-local
/// <c>HH:mm</c>: only members with a preferred slot that contains it are listed.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymTrainTogether)]
public sealed record SearchPartnersQuery(string? Search, string? Goal, ExperienceLevel? Level, TimeOnly? Time, string? Cursor, int? Take)
    : IQuery<CursorPage<PartnerSearchRowDto>>;
