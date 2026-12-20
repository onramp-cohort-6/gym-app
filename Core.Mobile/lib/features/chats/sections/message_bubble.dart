import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One message. The member's own messages sit at the end side and can be
/// deleted; others show the sender's name.
class MessageBubble extends StatelessWidget {
  const MessageBubble({
    required this.message,
    this.onDelete,
    this.onReport,
    super.key,
  });

  final ChatMessage message;

  /// Null for other members' messages.
  final VoidCallback? onDelete;

  /// Null for the member's own messages (nobody reports themselves).
  final VoidCallback? onReport;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final language = Localizations.localeOf(context).languageCode;
    final mine = message.isMine;
    final time = DateFormat.jm(language).format(message.sentAt);
    return Align(
      alignment: mine
          ? AlignmentDirectional.centerEnd
          : AlignmentDirectional.centerStart,
      child: ConstrainedBox(
        constraints: BoxConstraints(
          maxWidth: MediaQuery.sizeOf(context).width * 0.8,
        ),
        child: Container(
          margin: const EdgeInsetsDirectional.symmetric(
            horizontal: AppSpacing.lg,
            vertical: AppSpacing.xs,
          ),
          padding: const EdgeInsetsDirectional.all(AppSpacing.md),
          decoration: BoxDecoration(
            color: mine ? AppColors.primaryTint : AppColors.surfaceElevated,
            borderRadius: AppRadii.md,
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Flexible(
                    child: Text(
                      mine ? l10n.chatYou : message.senderName,
                      style: textTheme.labelMedium,
                    ),
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  Text(time, style: textTheme.labelSmall),
                  if (!mine && !message.isDeleted && onReport != null)
                    IconButton(
                      tooltip: l10n.chatReportMessage,
                      icon: const Icon(Symbols.flag, size: 18),
                      onPressed: onReport,
                    ),
                  if (mine && !message.isDeleted && onDelete != null)
                    IconButton(
                      tooltip: l10n.chatDeleteMessage,
                      icon: const Icon(Symbols.delete, size: 18),
                      onPressed: onDelete,
                    ),
                ],
              ),
              const SizedBox(height: AppSpacing.xs),
              if (message.isDeleted)
                Text(
                  l10n.chatMessageDeleted,
                  style: textTheme.bodyMedium!.copyWith(
                    fontStyle: FontStyle.italic,
                    color: AppColors.onSurfaceVariant,
                  ),
                )
              else
                Text(message.body, style: textTheme.bodyMedium),
            ],
          ),
        ),
      ),
    );
  }
}
