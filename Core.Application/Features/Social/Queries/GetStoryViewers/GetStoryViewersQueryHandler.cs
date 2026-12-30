using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;
using PostType = Core.Domain.Social.PostType;

namespace Core.Application.Features.Social.Queries.GetStoryViewers;

public sealed class GetStoryViewersQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPostRepository postRepository) : IRequestHandler<GetStoryViewersQuery, Result<CursorPage<StoryViewerDto>>>
{
    public async Task<Result<CursorPage<StoryViewerDto>>> Handle(GetStoryViewersQuery request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<CursorPage<StoryViewerDto>>.Failure(membership.Error);

        var story = await postRepository.GetVisibleAsync(request.StoryId, cancellationToken);
        if (story is null || story.Type != PostType.Story)
            return Result<CursorPage<StoryViewerDto>>.Failure(Error.NotFound("Post.NotFound", "Post not found."));
        if (story.AuthorUserId != membership.Value!.UserId)
            return Result<CursorPage<StoryViewerDto>>.Failure(Error.Forbidden("Post.NotAuthor", "Only the author can see who viewed a story."));

        (DateTimeOffset ViewedAt, Guid ViewerUserId)? before = null;
        if (!string.IsNullOrEmpty(request.Cursor) && CursorCodec.TryDecode(request.Cursor, out var viewedAt, out var viewerId))
            before = (viewedAt, viewerId);

        var take = CursorPage<StoryViewerDto>.ClampTake(request.Take);
        var rows = await postRepository.ListViewersAsync(story.Id, before, take + 1, cancellationToken);

        var page = rows.Take(take).ToList();
        var next = rows.Count > take ? CursorCodec.Encode(page[^1].ViewedAt, page[^1].UserId) : null;
        return Result<CursorPage<StoryViewerDto>>.Success(new CursorPage<StoryViewerDto>(
            [.. page.Select(r => new StoryViewerDto(
                SocialMapping.Author(r.UserId, r.FirstName, r.LastName, r.Username, r.AvatarUrl), r.ViewedAt))],
            next));
    }
}
