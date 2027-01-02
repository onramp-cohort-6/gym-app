using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;
using DomainCommentStatus = Core.Domain.Social.CommentStatus;
using DomainPostStatus = Core.Domain.Social.PostStatus;
using DomainPostType = Core.Domain.Social.PostType;

namespace Core.Application.Features.Social.Queries.GetModeratedContent;

public sealed class GetModeratedContentQueryHandler(
    ICallerContextService callerContextService,
    IContentModerationRepository repository,
    IMediaStorage mediaStorage) : IRequestHandler<GetModeratedContentQuery, Result<PagedResponse<ModeratedContentDto>>>
{
    private const int PreviewLength = 120;

    public async Task<Result<PagedResponse<ModeratedContentDto>>> Handle(
        GetModeratedContentQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<ModeratedContentDto>>.Failure(callerResult.Error);

        DomainPostType[] postTypes = request.Type switch
        {
            null => Enum.GetValues<DomainPostType>(),
            ModerationContentType.Post => [DomainPostType.Post],
            ModerationContentType.Reel => [DomainPostType.Reel],
            ModerationContentType.Story => [DomainPostType.Story],
            _ => [],
        };
        // The stored statuses behind the filter come from the same mapping as the status of a row.
        var postStatuses = Enum.GetValues<DomainPostStatus>()
            .Where(s => request.Status is null || ModerationSupport.ToContract(s) == request.Status).ToArray();
        DomainCommentStatus[] commentStatuses = request.Type is null or ModerationContentType.Comment
            ? Enum.GetValues<DomainCommentStatus>()
                .Where(s => request.Status is null || ModerationSupport.ToContract(s) == request.Status).ToArray()
            : [];

        var page = PageRequest.From(request.Page, request.PageSize);
        var (rows, total) = await repository.ListAsync(postTypes, postStatuses, commentStatuses, page, cancellationToken);

        // Only what staff hid has a staff reason; a post hidden because its author left does not.
        var hiddenByStaff = rows.Where(r => r.HiddenByStaff).Select(r => r.Id).ToList();
        var logged = hiddenByStaff.Count > 0
            ? await repository.GetLatestHiddenMetadataAsync(callerResult.Value!.WorkspaceId, hiddenByStaff, cancellationToken)
            : [];
        var publicUrl = rows.Any(r => r.ThumbnailKey is not null)
            ? await mediaStorage.GetPublicUrlBuilderAsync(cancellationToken)
            : null;

        var items = rows.Select(r => new ModeratedContentDto(
            r.Id,
            r.PostType switch
            {
                null => ModerationContentType.Comment,
                DomainPostType.Reel => ModerationContentType.Reel,
                DomainPostType.Story => ModerationContentType.Story,
                _ => ModerationContentType.Post,
            },
            SocialMapping.Author(r.AuthorUserId, r.FirstName, r.LastName, r.Username, r.AvatarUrl),
            Shorten(r.Text),
            r.ThumbnailKey is null ? null : publicUrl?.Invoke(r.ThumbnailKey),
            r.PostStatus is { } postStatus ? ModerationSupport.ToContract(postStatus) : ModerationSupport.ToContract(r.CommentStatus!.Value),
            logged.TryGetValue(r.Id, out var metadata) ? Reason(metadata) : null,
            r.CreatedAt)).ToList();

        return Result<PagedResponse<ModeratedContentDto>>.Success(PagedResponse<ModeratedContentDto>.Create(items, page, total));
    }

    private static string? Shorten(string? text)
    {
        if (text is null || text.Length <= PreviewLength)
            return text;

        // Never cut an emoji or another surrogate pair in half.
        var end = char.IsHighSurrogate(text[PreviewLength - 1]) ? PreviewLength - 1 : PreviewLength;
        return text[..end] + "…";
    }

    /// <summary>The reason in a log row; a support session wraps the details in <c>detail</c>.</summary>
    private static string? Reason(string? metadata)
    {
        if (metadata is null)
            return null;

        using var document = JsonDocument.Parse(metadata);
        var details = document.RootElement.TryGetProperty("detail", out var detail) ? detail : document.RootElement;
        return details.ValueKind == JsonValueKind.Object && details.TryGetProperty("reason", out var reason)
            ? reason.GetString()
            : null;
    }
}
