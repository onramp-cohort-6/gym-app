import 'package:gymhive/features/partners/partners_format.dart';
import 'package:gymhive/infrastructure/api/buddy_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One suggested member with the reason for the suggestion.
class BuddyCard extends StatelessWidget {
  const BuddyCard({
    required this.suggestion,
    required this.onDismiss,
    required this.onViewProfile,
    required this.onTrainTogether,
    super.key,
  });

  final BuddySuggestionDto suggestion;
  final VoidCallback onDismiss;
  final VoidCallback onViewProfile;

  /// Null hides the button.
  final VoidCallback? onTrainTogether;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    final textTheme = Theme.of(context).textTheme;
    final muted = textTheme.bodySmall!.copyWith(
      color: AppColors.onSurfaceVariant,
    );
    final avatar = suggestion.avatarUrl;
    final about = [
      if (suggestion.goals?.trim() case final goals? when goals.isNotEmpty)
        goals,
      ?levelLabel(l10n, suggestion.experienceLevel),
    ].join(' · ');
    final times = trainingTimeLines(l10n, language, suggestion.preferredTimes);

    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            spacing: AppSpacing.md,
            children: [
              AppAvatar(
                name: suggestion.displayName,
                image: avatar == null ? null : NetworkImage(avatar),
                size: 48,
              ),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  spacing: AppSpacing.xs,
                  children: [
                    Text(suggestion.displayName, style: textTheme.titleMedium),
                    if (about.isNotEmpty) Text(about, style: muted),
                    for (final line in times) Text(line, style: muted),
                  ],
                ),
              ),
              AppIconButton(
                icon: Symbols.close,
                label: l10n.buddyDismiss,
                onPressed: onDismiss,
              ),
            ],
          ),
          Text(suggestion.explanation),
          if (suggestion.sharedFactors.isNotEmpty)
            Wrap(
              spacing: AppSpacing.sm,
              runSpacing: AppSpacing.sm,
              children: [
                for (final factor in suggestion.sharedFactors)
                  AppStatusBadge(label: factor, status: AppStatus.accent),
              ],
            ),
          AppButton(
            label: l10n.partnersViewProfile,
            variant: AppButtonVariant.secondary,
            onPressed: onViewProfile,
          ),
          if (onTrainTogether != null)
            AppButton(
              label: l10n.partnersTrainTogether,
              onPressed: onTrainTogether,
            ),
        ],
      ),
    );
  }
}
