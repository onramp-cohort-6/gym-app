import 'package:gymhive/features/post_detail/post_detail_models.dart';
import 'package:gymhive/features/post_detail/sections/comment_tile.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// A main comment, the button that opens its replies and the replies. A reply
/// is shown one step in and never has replies of its own.
class CommentThread extends StatelessWidget {
  const CommentThread({
    required this.comment,
    required this.replies,
    required this.ownUserId,
    required this.isReplyTarget,
    required this.onReply,
    required this.onToggleReplies,
    required this.onMoreReplies,
    required this.onReport,
    required this.onDelete,
    super.key,
  });

  final CommentDto comment;

  /// Null while the replies are closed.
  final RepliesState? replies;
  final String? ownUserId;
  final bool isReplyTarget;
  final VoidCallback onReply;
  final VoidCallback onToggleReplies;
  final VoidCallback onMoreReplies;
  final ValueChanged<CommentDto> onReport;
  final ValueChanged<CommentDto> onDelete;

  bool _isOwn(CommentDto c) =>
      ownUserId != null && c.author.userId == ownUserId;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final open = replies;
    final textTheme = Theme.of(context).textTheme;
    final accentLabel = textTheme.labelLarge!.copyWith(color: AppColors.accent);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        CommentTile(
          comment: comment,
          isOwn: _isOwn(comment),
          isReplyTarget: isReplyTarget,
          onReply: onReply,
          onReport: () => onReport(comment),
          onDelete: () => onDelete(comment),
        ),
        if (comment.replyCount > 0 || open != null)
          Align(
            alignment: AlignmentDirectional.centerStart,
            child: TextButton(
              onPressed: onToggleReplies,
              style: TextButton.styleFrom(
                minimumSize: const Size(0, AppSizes.touchTarget),
              ),
              child: Text(
                open == null
                    ? l10n.commentShowReplies(comment.replyCount)
                    : l10n.commentHideReplies,
                style: accentLabel,
              ),
            ),
          ),
        if (open != null)
          Padding(
            padding: const EdgeInsetsDirectional.only(
              start: AppSpacing.xl,
              bottom: AppSpacing.sm,
            ),
            child: Container(
              padding: const EdgeInsetsDirectional.only(start: AppSpacing.md),
              decoration: const BoxDecoration(
                border: BorderDirectional(
                  start: BorderSide(color: AppColors.border),
                ),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                spacing: AppSpacing.sm,
                children: [
                  for (final reply in open.replies)
                    CommentTile(
                      key: ValueKey(reply.id),
                      comment: reply,
                      isReply: true,
                      isOwn: _isOwn(reply),
                      onReport: () => onReport(reply),
                      onDelete: () => onDelete(reply),
                    ),
                  if (open.failed)
                    AppStateView.error(
                      message: l10n.commentRepliesFailed,
                      onRetry: onMoreReplies,
                      isCompact: true,
                    )
                  else if (open.isLoading)
                    const AppStateView.loading()
                  else if (open.nextCursor != null)
                    Align(
                      alignment: AlignmentDirectional.centerStart,
                      child: TextButton(
                        onPressed: onMoreReplies,
                        style: TextButton.styleFrom(
                          minimumSize: const Size(0, AppSizes.touchTarget),
                        ),
                        child: Text(
                          l10n.commentMoreReplies,
                          style: accentLabel,
                        ),
                      ),
                    ),
                ],
              ),
            ),
          ),
      ],
    );
  }
}
