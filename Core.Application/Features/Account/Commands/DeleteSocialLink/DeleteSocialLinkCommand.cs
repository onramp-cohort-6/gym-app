using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.DeleteSocialLink;

public sealed record DeleteSocialLinkCommand(Guid SocialLinkId) : ICommand;
