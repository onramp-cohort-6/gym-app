using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetStories;

public sealed class GetStoriesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    ISocialFeedRepository feedRepository,
    IMediaStorage mediaStorage) : IRequestHandler<GetStoriesQuery, Result<ListResponse<StoryGroupDto>>>
{
    public async Task<Result<ListResponse<StoryGroupDto>>> Handle(GetStoriesQuery request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<ListResponse<StoryGroupDto>>.Failure(membership.Error);

        var rows = await feedRepository.ListActiveStoriesAsync(membership.Value!.UserId, DateTimeOffset.UtcNow, cancellationToken);

        // Same as the feed: null while media is not on R2, and not asked for when there is nothing to show.
        var publicUrl = rows.Count > 0 ? await mediaStorage.GetPublicUrlBuilderAsync(cancellationToken) : null;

        // Authors with something unseen first, then the newest story; inside a group the stories play oldest first.
        var groups = rows.GroupBy(r => r.AuthorUserId)
            .OrderByDescending(g => g.Any(r => !r.Seen))
            .ThenByDescending(g => g.Max(r => r.CreatedAt))
            .Select(g =>
            {
                var first = g.First();
                return new StoryGroupDto(
                    SocialMapping.Author(first.AuthorUserId, first.FirstName, first.LastName, first.Username, first.AvatarUrl),
                    g.Any(r => !r.Seen),
                    [.. g.Select(r => new StoryDto(r.Id, publicUrl?.Invoke(r.ObjectKey), r.Caption, r.CreatedAt, r.ExpiresAt, r.Seen))]);
            })
            .ToList();

        return Result<ListResponse<StoryGroupDto>>.Success(new ListResponse<StoryGroupDto>(groups));
    }
}
