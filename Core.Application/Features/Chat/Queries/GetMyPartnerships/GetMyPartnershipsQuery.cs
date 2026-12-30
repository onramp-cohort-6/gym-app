using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Queries.GetMyPartnerships;

/// <summary>My partnerships in the session gym, active and ended (GET /me/partnerships).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymTrainTogether)]
public sealed record GetMyPartnershipsQuery : IQuery<ListResponse<PartnershipDto>>;
