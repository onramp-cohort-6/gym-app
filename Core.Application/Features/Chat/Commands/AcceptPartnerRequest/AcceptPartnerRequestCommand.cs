using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.AcceptPartnerRequest;

/// <summary>Accept a request (receiver only): creates the partnership and its chat (POST /partner-requests/{id}/accept).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymTrainTogether)]
public sealed record AcceptPartnerRequestCommand(Guid Id) : ICommand<PartnerRequestAcceptedDto>;
