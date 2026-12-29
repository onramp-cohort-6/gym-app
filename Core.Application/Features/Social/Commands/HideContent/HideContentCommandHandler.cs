using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.HideContent;

/// <summary>
/// Hides a post or comment of the session gym. The feed and the comment lists read only Published rows, so it leaves the app
/// at once. Hiding twice is fine, and a deleted item stays deleted. The reason goes to the activity log, not a column.
/// </summary>
public sealed class HideContentCommandHandler(
    ICallerContextService callerContextService,
    IContentModerationRepository repository,
    IActivityLogService activityLogService) : IRequestHandler<HideContentCommand, Result<ModerationResultDto>>
{
    public async Task<Result<ModerationResultDto>> Handle(HideContentCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ModerationResultDto>.Failure(callerResult.Error);

        var item = request.Kind == ModeratedKind.Post
            ? await repository.GetPostAsync(request.Id, cancellationToken)
            : await repository.GetCommentAsync(request.Id, cancellationToken);
        if (item is null)
            return Result<ModerationResultDto>.Failure(ModerationSupport.NotFound(request.Kind));

        var hidden = request.Kind == ModeratedKind.Post
            ? await repository.TryHidePostAsync(item.Id, cancellationToken)
            : await repository.TryHideCommentAsync(item.Id, cancellationToken);
        if (hidden)
        {
            await activityLogService.LogAsync(
                userId: callerResult.Value!.UserId, workspaceId: item.WorkspaceId, entityType: ModerationSupport.EntityType(request.Kind),
                entityId: item.Id, action: "Hidden", metadata: ModerationSupport.Metadata(request.Reason.Trim()),
                cancellationToken: cancellationToken);
            return Result<ModerationResultDto>.Success(new ModerationResultDto(item.Id, ModerationContentStatus.Hidden));
        }

        return Result<ModerationResultDto>.Success(new ModerationResultDto(item.Id, Current(request.Kind, item)));
    }

    /// <summary>The status as read before the update; a row that was not Published (hidden already, deleted) keeps it.</summary>
    private static ModerationContentStatus Current(ModeratedKind kind, ModeratedItem item) => kind == ModeratedKind.Post
        ? ModerationSupport.ToContract(item.PostStatus!.Value)
        : ModerationSupport.ToContract(item.CommentStatus!.Value);
}
