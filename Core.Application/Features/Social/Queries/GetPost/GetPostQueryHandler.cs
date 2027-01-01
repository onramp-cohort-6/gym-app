using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetPost;

public sealed class GetPostQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    ISocialFeedRepository feedRepository,
    IMediaStorage mediaStorage) : IRequestHandler<GetPostQuery, Result<PostDto>>
{
    public async Task<Result<PostDto>> Handle(GetPostQuery request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<PostDto>.Failure(membership.Error);

        var row = await feedRepository.GetPostAsync(request.PostId, membership.Value!.UserId, cancellationToken);
        if (row is null)
            return Result<PostDto>.Failure(Error.NotFound("Post.NotFound", "Post not found."));

        // Only the author gets here before the media is Ready: no URL then, as the stored file is still the raw upload.
        if (!row.MediaReady)
            return Result<PostDto>.Success(SocialMapping.ToDto(row, null) with { Status = PostStatus.Pending });

        return Result<PostDto>.Success(SocialMapping.ToDto(row, await mediaStorage.GetPublicUrlBuilderAsync(cancellationToken)));
    }
}
