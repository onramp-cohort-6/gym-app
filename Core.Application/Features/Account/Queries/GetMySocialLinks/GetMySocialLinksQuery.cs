using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Queries.GetMySocialLinks;

public sealed record GetMySocialLinksQuery : IQuery<IReadOnlyList<SocialLinkResponse>>;

public sealed record SocialLinkResponse(
    Guid Id,
    string Name,
    string Link);
