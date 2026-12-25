import 'package:gymhive/features/post_detail/post_detail_models.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

enum _CommentAction { report, delete }

/// One comment or reply. A reply has no Reply button: replies go one level
/// deep, so an answer to it is a reply to the main comment.
class CommentTile extends StatelessWidget {
  const CommentTile({
    required this.comment,
    required this.isOwn,
    required this.onReport,
    required this.onDelete,
    this.isReply = false,
    this.isReplyTarget = false,
    this.onReply,
    super.key,
  });

  final CommentDto comment;
  final bool isReply;

  /// The comment the composer is answering.
  final bool isReplyTarget;
  final bool isOwn;
  final VoidCallback? onReply;
  final VoidCallback onReport;
  final VoidCallback onDelete;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final language = Localizations.localeOf(context).languageCode;
    final visible = isCommentVisible(comment);
    final avatar = comment.author.avatarUrl;
    final time = comment.createdAtUtc.toLocal();
    final count = NumberFormat.compact(locale: language)
        .format(comment.likeCount);

    return DecoratedBox(
      decoration: BoxDecoration(
        color: isReply ? AppColors.surfaceElevated : AppColors.surface,
        borderRadius: AppRadii.lg,
        border: Border.all(
          color: isReplyTarget ? AppColors.accent : AppColors.border,
        ),
      ),
      child: Padding(
        padding: const EdgeInsetsDirectional.only(
          start: AppSpacing.md,
          top: AppSpacing.md,
          bottom: AppSpacing.sm,
          end: AppSpacing.xs,
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          spacing: AppSpacing.xs,
          children: [
            Row(
              spacing: AppSpacing.sm,
              children: [
                AppAvatar(
                  name: comment.author.displayName,
                  image: avatar == null ? null : NetworkImage(avatar),
                  size: isReply ? 28 : 32,
                ),
                Expanded(
                  child: Text.rich(
                    TextSpan(
                      children: [
                        TextSpan(
                          text: comment.author.displayName,
                          style: textTheme.titleMedium,
                        ),
                        TextSpan(
                          text:
                              '  ${DateFormat.MMMd(language).add_jm().format(time)}',
                          style: textTheme.bodySmall!.tabular.copyWith(
                            color: AppColors.onSurfaceVariant,
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
                if (visible)
                  PopupMenuButton<_CommentAction>(
                    tooltip: l10n.commentOptions,
                    icon: const Icon(
                      Symbols.more_horiz,
                      color: AppColors.onSurfaceVariant,
                    ),
                    onSelected: (action) => switch (action) {
                      _CommentAction.report => onReport(),
                      _CommentAction.delete => onDelete(),
                    },
                    itemBuilder: (context) => [
                      PopupMenuItem(
                        value: _CommentAction.report,
                        child: Text(l10n.commentReport),
                      ),
                      if (isOwn)
                        PopupMenuItem(
                          value: _CommentAction.delete,
                          child: Text(
                            l10n.commentDelete,
                            style: const TextStyle(
                              color: AppColors.errorForeground,
                            ),
                          ),
                        ),
                    ],
                  )
                else
                  const SizedBox(height: AppSizes.touchTarget),
              ],
            ),
            Padding(
              padding: const EdgeInsetsDirectional.only(end: AppSpacing.md),
              child: Text(
                visible ? comment.body : l10n.commentRemoved,
                style: visible
                    ? textTheme.bodyMedium
                    : textTheme.bodyMedium!.copyWith(
                        color: AppColors.onSurfaceVariant,
                        fontStyle: FontStyle.italic,
                      ),
              ),
            ),
            if (visible)
              Row(
                spacing: AppSpacing.lg,
                children: [
                  // The count only. Liking a comment belongs to #102.
                  Semantics(
                    label: l10n.homeLikes(comment.likeCount),
                    excludeSemantics: true,
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      spacing: AppSpacing.xs,
                      children: [
                        const Icon(
                          Symbols.favorite,
                          size: AppSizes.iconSm,
                          color: AppColors.onSurfaceVariant,
                        ),
                        Text(
                          count,
                          style: textTheme.labelSmall!.tabular.copyWith(
                            color: AppColors.onSurfaceVariant,
                          ),
                        ),
                      ],
                    ),
                  ),
                  if (onReply != null)
                    TextButton(
                      onPressed: onReply,
                      style: TextButton.styleFrom(
                        foregroundColor: AppColors.onSurfaceVariant,
                        minimumSize: const Size(0, AppSizes.touchTarget),
                      ),
                      child: Text(l10n.commentReply),
                    ),
                ],
              ),
          ],
        ),
      ),
    );
  }
}
