using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.AddSocialLink;

public sealed class AddSocialLinkCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<AddSocialLinkCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AddSocialLinkCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<Guid>.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<Guid>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var socialLink = new SocialLink
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Name = request.Name,
            Link = request.Link
        };

        user.SocialLinks.Add(socialLink);
        await userRepository.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(socialLink.Id);
    }
}
