using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.UpdateSocialLink;

public sealed class UpdateSocialLinkCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<UpdateSocialLinkCommand, Result>
{
    public async Task<Result> Handle(UpdateSocialLinkCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        // Scoped to the caller's own social links only — a social link belonging to another
        // user simply won't be found in this collection, so there's no separate ownership
        // check to write; the lookup itself is the scoping.
        var socialLink = user.SocialLinks.FirstOrDefault(s => s.Id == request.SocialLinkId);
        if (socialLink is null)
            return Result.Failure(Error.NotFound("SocialLink.NotFound", "Social link not found."));

        if (request.Name is not null) socialLink.Name = request.Name;
        if (request.Link is not null) socialLink.Link = request.Link;

        await userRepository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
