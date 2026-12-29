using System.Text.Json;
using Core.Application.Common;
using Core.Application.Features.Social.Commands.HideContent;
using Core.Application.Features.Social.Contracts;
using DomainCommentStatus = Core.Domain.Social.CommentStatus;
using DomainPostStatus = Core.Domain.Social.PostStatus;

namespace Core.Application.Features.Social;

internal static class ModerationSupport
{
    public static Error NotFound(ModeratedKind kind) => kind == ModeratedKind.Post
        ? Error.NotFound("Post.NotFound", "Post not found.")
        : Error.NotFound("Comment.NotFound", "Comment not found.");

    public static string EntityType(ModeratedKind kind) => kind == ModeratedKind.Post ? "Post" : "Comment";

    /// <summary>Activity log metadata: the staff reason only, never the caption or comment text.</summary>
    public static string Metadata(string? reason) => JsonSerializer.Serialize(new { reason });

    public static ModerationContentStatus ToContract(DomainPostStatus status) => status switch
    {
        DomainPostStatus.Hidden => ModerationContentStatus.Hidden,
        DomainPostStatus.Deleted or DomainPostStatus.Expired => ModerationContentStatus.Deleted,
        _ => ModerationContentStatus.Published,
    };

    public static ModerationContentStatus ToContract(DomainCommentStatus status) => status switch
    {
        DomainCommentStatus.Hidden => ModerationContentStatus.Hidden,
        DomainCommentStatus.Deleted => ModerationContentStatus.Deleted,
        _ => ModerationContentStatus.Published,
    };
}
