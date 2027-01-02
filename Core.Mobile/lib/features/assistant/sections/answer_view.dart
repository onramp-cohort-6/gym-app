import 'package:gymhive/features/assistant/assistant_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One message. Answers show numbered source chips; a not-sure answer offers
/// to send the question to staff; a staff reply is labelled as staff.
class AnswerView extends StatelessWidget {
  const AnswerView({
    required this.message,
    required this.onOpenSource,
    required this.onAskStaff,
    super.key,
  });

  final AssistantMessage message;

  /// Opens the sources page for this message.
  final VoidCallback onOpenSource;

  /// Null while staff requests are not available: the button is not shown.
  final VoidCallback? onAskStaff;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final isUser = message.role == AssistantRole.user;
    return Align(
      alignment: isUser
          ? AlignmentDirectional.centerEnd
          : AlignmentDirectional.centerStart,
      child: ConstrainedBox(
        constraints: BoxConstraints(
          maxWidth: MediaQuery.sizeOf(context).width * 0.88,
        ),
        child: Container(
          margin: const EdgeInsetsDirectional.symmetric(
            horizontal: AppSpacing.lg,
            vertical: AppSpacing.xs,
          ),
          padding: const EdgeInsetsDirectional.all(AppSpacing.md),
          decoration: BoxDecoration(
            color: isUser ? AppColors.primaryTint : AppColors.surfaceElevated,
            borderRadius: AppRadii.md,
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (message.role == AssistantRole.staff)
                Padding(
                  padding: const EdgeInsetsDirectional.only(
                    bottom: AppSpacing.xs,
                  ),
                  child: AppStatusBadge(
                    label: l10n.assistantFromStaff,
                    status: AppStatus.accent,
                  ),
                )
              else if (!isUser)
                Padding(
                  padding: const EdgeInsetsDirectional.only(
                    bottom: AppSpacing.xs,
                  ),
                  child: Text(
                    l10n.assistantLabel,
                    style: textTheme.labelMedium!.copyWith(
                      color: AppColors.accent,
                    ),
                  ),
                ),
              if (message.isLowConfidence && message.citations.isEmpty)
                AppBanner(
                  message: l10n.assistantLowConfidence,
                  status: AppStatus.warning,
                )
              else ...[
                Text(message.content, style: textTheme.bodyMedium),
                if (message.isLowConfidence) ...[
                  const SizedBox(height: AppSpacing.sm),
                  AppBanner(
                    message: l10n.assistantLowConfidenceWithSources,
                    status: AppStatus.warning,
                  ),
                ],
              ],
              if (message.citations.isNotEmpty) ...[
                const SizedBox(height: AppSpacing.sm),
                Wrap(
                  spacing: AppSpacing.sm,
                  runSpacing: AppSpacing.xs,
                  children: [
                    for (final c in message.citations)
                      ActionChip(
                        avatar: const Icon(Symbols.description, size: 16),
                        label: Text('[${c.rank}] ${c.title}'),
                        tooltip: l10n.assistantOpenSource(c.rank, c.title),
                        onPressed: onOpenSource,
                      ),
                  ],
                ),
              ],
              if (message.isLowConfidence && onAskStaff != null) ...[
                const SizedBox(height: AppSpacing.sm),
                AppButton(
                  label: l10n.assistantAskStaff,
                  icon: Symbols.support_agent,
                  variant: AppButtonVariant.secondary,
                  onPressed: onAskStaff,
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}
