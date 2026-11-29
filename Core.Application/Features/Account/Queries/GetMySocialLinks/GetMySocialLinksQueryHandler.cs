using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Queries.GetMySocialLinks;

public sealed class GetMySocialLinksQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<GetMySocialLinksQuery, Result<IReadOnlyList<SocialLinkResponse>>>
{
    public async Task<Result<IReadOnlyList<SocialLinkResponse>>> Handle(GetMySocialLinksQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<SocialLinkResponse>>.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<IReadOnlyList<SocialLinkResponse>>.Failure(Error.NotFound("User.NotFound", "User not found."));

        IReadOnlyList<SocialLinkResponse> response = user.SocialLinks
            .Select(s => new SocialLinkResponse(s.Id, s.Name, s.Link))
            .ToList();

        return Result<IReadOnlyList<SocialLinkResponse>>.Success(response);
    }
}
