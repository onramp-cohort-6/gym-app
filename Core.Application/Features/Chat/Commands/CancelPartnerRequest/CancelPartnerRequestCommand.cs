using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.CancelPartnerRequest;

/// <summary>Withdraw my own request (sender only) (POST /partner-requests/{id}/cancel).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymTrainTogether)]
public sealed record CancelPartnerRequestCommand(Guid Id) : ICommand<PartnerRequestStateDto>;
