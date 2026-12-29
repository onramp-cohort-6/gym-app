using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Social.Commands.HideContent;
using Core.Application.Features.Social.Contracts;
using PostStatus = Core.Domain.Social.PostStatus;

namespace Core.Application.Features.Social.Commands.RestoreContent;

/// <summary>
/// Restores a post or comment that staff hid. Anything else is left as it is and the real status is returned: a deleted item
/// stays deleted, and a post hidden because its author left stays hidden. A story past its expiry goes back to Expired, not
/// Published.
/// </summary>
public sealed class RestoreContentCommandHandler(
    ICallerContextService callerContextService,
    IContentModerationRepository repository,
    IActivityLogService activityLogService) : IRequestHandler<RestoreContentCommand, Result<ModerationResultDto>>
{
    public async Task<Result<ModerationResultDto>> Handle(RestoreContentCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ModerationResultDto>.Failure(callerResult.Error);

        var item = request.Kind == ModeratedKind.Post
            ? await repository.GetPostAsync(request.Id, cancellationToken)
            : await repository.GetCommentAsync(request.Id, cancellationToken);
        if (item is null)
            return Result<ModerationResultDto>.Failure(ModerationSupport.NotFound(request.Kind));

        PostStatus? target = null;
        bool restored;
        if (request.Kind == ModeratedKind.Post)
        {
            target = item.ExpiresAt is { } expires && expires <= DateTimeOffset.UtcNow ? PostStatus.Expired : PostStatus.Published;
            restored = await repository.TryRestorePostAsync(item.Id, target.Value, cancellationToken);
        }
        else
        {
            restored = await repository.TryRestoreCommentAsync(item.Id, cancellationToken);
        }

        if (!restored)
        {
            var status = request.Kind == ModeratedKind.Post
                ? ModerationSupport.ToContract(item.PostStatus!.Value)
                : ModerationSupport.ToContract(item.CommentStatus!.Value);
            return Result<ModerationResultDto>.Success(new ModerationResultDto(item.Id, status));
        }

        await activityLogService.LogAsync(
            userId: callerResult.Value!.UserId, workspaceId: item.WorkspaceId, entityType: ModerationSupport.EntityType(request.Kind),
            entityId: item.Id, action: "Restored", metadata: ModerationSupport.Metadata(request.Reason?.Trim()),
            cancellationToken: cancellationToken);
        var result = target == PostStatus.Expired ? ModerationContentStatus.Deleted : ModerationContentStatus.Published;
        return Result<ModerationResultDto>.Success(new ModerationResultDto(item.Id, result));
    }
}
