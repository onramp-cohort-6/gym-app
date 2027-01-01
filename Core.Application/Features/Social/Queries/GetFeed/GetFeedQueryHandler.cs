using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetFeed;

public sealed class GetFeedQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    ISocialFeedRepository feedRepository,
    IMediaStorage mediaStorage) : IRequestHandler<GetFeedQuery, Result<CursorPage<PostDto>>>
{
    public async Task<Result<CursorPage<PostDto>>> Handle(GetFeedQuery request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<CursorPage<PostDto>>.Failure(membership.Error);

        (DateTimeOffset CreatedAt, Guid Id)? before = null;
        if (!string.IsNullOrEmpty(request.Cursor) && CursorCodec.TryDecode(request.Cursor, out var createdAt, out var id))
            before = (createdAt, id);

        var take = CursorPage<PostDto>.ClampTake(request.Take);
        var rows = await feedRepository.ListFeedAsync(membership.Value!.UserId, before, take + 1, request.ReelsOnly, cancellationToken);

        var page = rows.Take(take).ToList();
        var next = rows.Count > take ? CursorCodec.Encode(page[^1].CreatedAt, page[^1].Id) : null;

        // Null while media is not on R2. Not asked for an empty page, so an unconfigured store does not fail it.
        var publicUrl = page.Count > 0 ? await mediaStorage.GetPublicUrlBuilderAsync(cancellationToken) : null;

        return Result<CursorPage<PostDto>>.Success(
            new CursorPage<PostDto>([.. page.Select(row => SocialMapping.ToDto(row, publicUrl))], next));
    }
}
