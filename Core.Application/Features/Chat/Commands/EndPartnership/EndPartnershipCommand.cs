using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.EndPartnership;

/// <summary>End a partnership (either partner, alone); its chat becomes read-only (POST /partnerships/{id}/end).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymTrainTogether)]
public sealed record EndPartnershipCommand(Guid Id) : ICommand<PartnershipEndedDto>;
