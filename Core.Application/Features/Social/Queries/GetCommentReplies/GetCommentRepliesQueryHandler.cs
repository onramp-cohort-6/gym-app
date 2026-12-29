using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;
using CommentStatus = Core.Domain.Social.CommentStatus;

namespace Core.Application.Features.Social.Queries.GetCommentReplies;

public sealed class GetCommentRepliesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPostRepository postRepository,
    ICommentRepository commentRepository) : IRequestHandler<GetCommentRepliesQuery, Result<CursorPage<CommentDto>>>
{
    public async Task<Result<CursorPage<CommentDto>>> Handle(GetCommentRepliesQuery request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<CursorPage<CommentDto>>.Failure(membership.Error);

        // A reply has no replies of its own (one level), and a deleted or hidden comment or a post nobody can see is not found.
        var notFound = Result<CursorPage<CommentDto>>.Failure(Error.NotFound("Comment.NotFound", "Comment not found."));
        var comment = await commentRepository.GetParentAsync(request.CommentId, cancellationToken);
        if (comment is null || comment.Status != CommentStatus.Published || comment.ParentCommentId is not null
            || await postRepository.GetVisibleAsync(comment.PostId, cancellationToken) is null)
            return notFound;

        return Result<CursorPage<CommentDto>>.Success(await CommentPaging.ReadAsync(
            commentRepository, membership.Value!.UserId, comment.PostId, comment.Id, request.Cursor, request.Take, cancellationToken));
    }
}
