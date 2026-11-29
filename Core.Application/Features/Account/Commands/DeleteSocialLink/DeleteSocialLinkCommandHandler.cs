using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.DeleteSocialLink;

public sealed class DeleteSocialLinkCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<DeleteSocialLinkCommand, Result>
{
    public async Task<Result> Handle(DeleteSocialLinkCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        var socialLink = user.SocialLinks.FirstOrDefault(s => s.Id == request.SocialLinkId);
        if (socialLink is null)
            return Result.Failure(Error.NotFound("SocialLink.NotFound", "Social link not found."));

        user.SocialLinks.Remove(socialLink);
        await userRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
