using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social;

/// <summary>The cursor page of comments that the post and the replies routes share.</summary>
internal static class CommentPaging
{
    public static async Task<CursorPage<CommentDto>> ReadAsync(
        ICommentRepository comments, Guid userId, Guid postId, Guid? parentCommentId, string? cursor, int? requestedTake,
        CancellationToken cancellationToken)
    {
        (DateTimeOffset CreatedAt, Guid Id)? before = null;
        if (!string.IsNullOrEmpty(cursor) && CursorCodec.TryDecode(cursor, out var createdAt, out var id))
            before = (createdAt, id);

        var take = CursorPage<CommentDto>.ClampTake(requestedTake);
        var rows = await comments.ListAsync(userId, postId, parentCommentId, before, take + 1, cancellationToken);

        var page = rows.Take(take).ToList();
        var next = rows.Count > take ? CursorCodec.Encode(page[^1].CreatedAt, page[^1].Id) : null;
        return new CursorPage<CommentDto>([.. page.Select(SocialMapping.ToDto)], next);
    }
}
