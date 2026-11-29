using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.AddSocialLink;

public sealed record AddSocialLinkCommand(
    string Name,
    string Link) : ICommand<Guid>;
