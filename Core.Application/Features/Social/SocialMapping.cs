using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Social.Contracts;
using DomainPostType = Core.Domain.Social.PostType;

namespace Core.Application.Features.Social;

internal static class SocialMapping
{
    public static PostDto ToDto(FeedPostRow r, Func<string, string>? publicUrl)
    {
        var name = $"{r.FirstName} {r.LastName}".Trim();
        var mediaUrl = publicUrl?.Invoke(r.ObjectKey);
        return new PostDto(
            r.Id,
            r.Type == DomainPostType.Reel ? PostType.Reel : PostType.Post,
            new MemberRef(r.AuthorUserId, name.Length > 0 ? name : r.Username ?? string.Empty, r.AvatarUrl),
            r.Caption,
            r.MediaAssetId,
            mediaUrl,
            r.ThumbnailKey is null ? null : publicUrl?.Invoke(r.ThumbnailKey),
            mediaUrl is null ? null : r.Width,
            mediaUrl is null ? null : r.Height,
            PostStatus.Published,
            r.CreatedAt,
            r.ExpiresAt,
            r.LikeCount,
            r.CommentCount,
            r.ViewCount,
            r.LikedByMe);
    }

    public static CommentDto ToDto(CommentRow r)
    {
        var name = $"{r.FirstName} {r.LastName}".Trim();
        return new CommentDto(
            r.Id, r.PostId, r.ParentCommentId,
            new MemberRef(r.AuthorUserId, name.Length > 0 ? name : r.Username ?? string.Empty, r.AvatarUrl),
            r.Body, CommentStatus.Published, r.CreatedAt, r.LikeCount, r.ReplyCount, r.LikedByMe);
    }
}
