using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;
using Core.Domain.Notifications;
using Core.Domain.Social;
using CommentStatus = Core.Domain.Social.CommentStatus;
using PostType = Core.Domain.Social.PostType;

namespace Core.Application.Features.Social.Commands.AddComment;

public sealed class AddCommentCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPostRepository postRepository,
    ICommentRepository commentRepository,
    IUserRepository userRepository,
    IGymNotifier notifier,
    ILogger<AddCommentCommandHandler> logger) : IRequestHandler<AddCommentCommand, Result<CommentDto>>
{
    public async Task<Result<CommentDto>> Handle(AddCommentCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<CommentDto>.Failure(membership.Error);
        var userId = membership.Value!.UserId;

        var postNotFound = Error.NotFound("Post.NotFound", "Post not found.");
        var commentNotFound = Error.NotFound("Comment.NotFound", "Comment not found.");

        // Stories take no comments (replies to a story go through chat), so a story is not found here.
        var post = await postRepository.GetVisibleAsync(request.PostId, cancellationToken);
        if (post is null || post.Type == PostType.Story)
            return Result<CommentDto>.Failure(postNotFound);

        CommentParent? parent = null;
        if (request.Comment.ParentCommentId is { } parentId)
        {
            parent = await commentRepository.GetParentAsync(parentId, cancellationToken);
            if (parent is null || parent.PostId != post.Id)
                return Result<CommentDto>.Failure(commentNotFound);
            if (parent.ParentCommentId is not null)
                return Result<CommentDto>.Failure(Error.Validation("Comment.ReplyTooDeep", "You can't reply to a reply. Reply to the main comment."));
            if (parent.Status != CommentStatus.Published)
                return Result<CommentDto>.Failure(commentNotFound);
        }

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            WorkspaceId = membership.Value.WorkspaceId,
            PostId = post.Id,
            AuthorUserId = userId,
            ParentCommentId = parent?.Id,
            Body = request.Comment.Body.Trim(),
        };
        switch (await commentRepository.TryAddAsync(comment, cancellationToken))
        {
            case AddCommentOutcome.PostGone:
                return Result<CommentDto>.Failure(postNotFound);
            case AddCommentOutcome.ParentGone:
                return Result<CommentDto>.Failure(commentNotFound);
        }

        var author = (await userRepository.GetByIdAsync(userId, cancellationToken))!;

        // After the save. A reply tells the author of the comment, a comment the author of the post; never the writer.
        var recipient = parent?.AuthorUserId ?? post.AuthorUserId;
        if (recipient != userId)
        {
            var name = $"{author.FirstName} {author.LastName}".Trim();
            if (name.Length == 0)
                name = author.Username ?? "Someone";
            var what = parent is null ? "commented on your post" : "replied to your comment";
            await notifier.TryAsync(new GymNotification(
                comment.WorkspaceId, [recipient], NotificationType.Info, "New comment", $"{name} {what}.",
                "Post", post.Id, GymNotificationKind.Comment), logger, "Comment", cancellationToken);
        }

        var row = new CommentRow(
            comment.Id, comment.PostId, comment.ParentCommentId, userId, author.FirstName, author.LastName, author.Username,
            author.ProfilePicUrl, comment.Body, comment.CreatedAt, 0, 0, false);
        return Result<CommentDto>.Success(SocialMapping.ToDto(row));
    }
}
