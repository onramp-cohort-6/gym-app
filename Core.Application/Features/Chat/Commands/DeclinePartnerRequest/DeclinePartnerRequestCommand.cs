using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.DeclinePartnerRequest;

/// <summary>Decline a request (receiver only); the sender then waits the gym's decline wait (POST /partner-requests/{id}/decline).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymTrainTogether)]
public sealed record DeclinePartnerRequestCommand(Guid Id) : ICommand<PartnerRequestStateDto>;
