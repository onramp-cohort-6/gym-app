using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;
using PostType = Core.Domain.Social.PostType;

namespace Core.Application.Features.Social.Queries.GetPostComments;

public sealed class GetPostCommentsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPostRepository postRepository,
    ICommentRepository commentRepository) : IRequestHandler<GetPostCommentsQuery, Result<CursorPage<CommentDto>>>
{
    public async Task<Result<CursorPage<CommentDto>>> Handle(GetPostCommentsQuery request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<CursorPage<CommentDto>>.Failure(membership.Error);

        var post = await postRepository.GetVisibleAsync(request.PostId, cancellationToken);
        if (post is null || post.Type == PostType.Story)
            return Result<CursorPage<CommentDto>>.Failure(Error.NotFound("Post.NotFound", "Post not found."));

        return Result<CursorPage<CommentDto>>.Success(
            await CommentPaging.ReadAsync(commentRepository, membership.Value!.UserId, post.Id, null, request.Cursor, request.Take, cancellationToken));
    }
}
