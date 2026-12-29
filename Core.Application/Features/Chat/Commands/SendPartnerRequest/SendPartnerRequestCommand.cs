using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.SendPartnerRequest;

/// <summary>Ask a member to train together (<c>POST /partner-requests</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymTrainTogether)]
public sealed record SendPartnerRequestCommand(CreatePartnerRequest Request) : ICommand<PartnerRequestCreatedDto>;
