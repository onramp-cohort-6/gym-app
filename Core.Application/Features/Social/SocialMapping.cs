using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Social.Contracts;
using DomainPostType = Core.Domain.Social.PostType;

namespace Core.Application.Features.Social;

internal static class SocialMapping
{
    public static MemberRef Author(Guid userId, string? firstName, string? lastName, string? username, string? avatarUrl)
    {
        var name = $"{firstName} {lastName}".Trim();
        return new MemberRef(userId, name.Length > 0 ? name : username ?? string.Empty, avatarUrl);
    }

    public static PostDto ToDto(FeedPostRow r, Func<string, string>? publicUrl)
    {
        var mediaUrl = publicUrl?.Invoke(r.ObjectKey);
        return new PostDto(
            r.Id,
            r.Type switch { DomainPostType.Reel => PostType.Reel, DomainPostType.Story => PostType.Story, _ => PostType.Post },
            Author(r.AuthorUserId, r.FirstName, r.LastName, r.Username, r.AvatarUrl),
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

    public static CommentDto ToDto(CommentRow r) => new(
        r.Id, r.PostId, r.ParentCommentId,
        Author(r.AuthorUserId, r.FirstName, r.LastName, r.Username, r.AvatarUrl),
        r.Body, CommentStatus.Published, r.CreatedAt, r.LikeCount, r.ReplyCount, r.LikedByMe);
}
