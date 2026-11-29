using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.UpdateSocialLink;

public sealed record UpdateSocialLinkCommand(
    Guid SocialLinkId,
    string? Name,
    string? Link) : ICommand;
