using System.Text.Json.Serialization;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Social.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<PostType>))]
public enum PostType { Post, Reel, Story }

[JsonConverter(typeof(JsonStringEnumConverter<PostStatus>))]
public enum PostStatus { Pending, Published, Hidden, Expired, Deleted }

[JsonConverter(typeof(JsonStringEnumConverter<CommentStatus>))]
public enum CommentStatus { Published, Hidden, Deleted }

/// <summary>Kind of content on the moderation page (reels and stories are posts with that type).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ModerationContentType>))]
public enum ModerationContentType { Post, Reel, Story, Comment }

/// <summary>Status filter of the moderation page, shared by posts and comments.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ModerationContentStatus>))]
public enum ModerationContentStatus { Published, Hidden, Deleted }

/// <summary>
/// A post, reel or story. <c>MediaWidth</c> and <c>MediaHeight</c> are the pixels of the file behind <c>MediaUrl</c>, null when it is null.
/// </summary>
public sealed record PostDto(
    Guid Id, PostType Type, MemberRef Author, string? Caption, Guid? MediaAssetId, string? MediaUrl, string? ThumbnailUrl,
    int? MediaWidth, int? MediaHeight, PostStatus Status, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, int LikeCount, int CommentCount,
    int ViewCount, bool LikedByMe);

public sealed record CreatePostRequest(PostType Type, string? Caption, Guid? MediaAssetId);

public sealed record StoryDto(Guid Id, string? MediaUrl, string? Caption, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, bool Seen);

public sealed record StoryGroupDto(MemberRef Author, bool HasUnseen, IReadOnlyList<StoryDto> Stories);

public sealed record StoryViewerDto(MemberRef Member, DateTimeOffset ViewedAt);

public sealed record LikeStateDto(Guid Id, bool Liked, int LikeCount);

public sealed record CommentDto(
    Guid Id, Guid PostId, Guid? ParentCommentId, MemberRef Author, string Body, CommentStatus Status, DateTimeOffset CreatedAt,
    int LikeCount, int ReplyCount, bool LikedByMe);

public sealed record CreateCommentRequest(string Body, Guid? ParentCommentId);

public sealed record ModeratedContentDto(
    Guid Id, ModerationContentType Type, MemberRef Author, string? Preview, string? ThumbnailUrl, ModerationContentStatus Status,
    string? HiddenReason, DateTimeOffset CreatedAt);

public sealed record HideContentRequest(string Reason);

public sealed record RestoreContentRequest(string? Reason);

public sealed record ModerationResultDto(Guid Id, ModerationContentStatus Status);
