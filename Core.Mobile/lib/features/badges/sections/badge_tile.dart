import 'package:gymhive/features/badges/badges_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The icon of a badge, from the API's `iconKey` such as `badge-firststep`.
IconData badgeIcon(String iconKey) => switch (iconKey) {
  'badge-firststep' => Symbols.footprint,
  'badge-regular' => Symbols.event_available,
  'badge-ironhabit' => Symbols.fitness_center,
  'badge-comeback' => Symbols.restart_alt,
  'badge-trainingbuddy' => Symbols.group,
  'badge-recruiter' => Symbols.person_add,
  'badge-challenger' => Symbols.flag,
  'badge-podium' => Symbols.emoji_events,
  _ => Symbols.military_tech,
};

/// "Earned Dec 2, 2026", or "Locked · 4 / 12".
String badgeStatus(BuildContext context, GymBadge badge) {
  final l10n = AppLocalizations.of(context);
  final language = Localizations.localeOf(context).languageCode;
  final at = badge.awardedAt;
  if (badge.isEarned) {
    if (at == null) return l10n.badgeEarned;
    final date = DateFormat.yMMMd(language)..useNativeDigits = false;
    return l10n.badgeEarnedOn(date.format(at.toLocal()));
  }
  final numbers = NumberFormat.decimalPattern(language);
  return l10n.badgeLocked(
    numbers.format(badge.progressCurrent),
    numbers.format(badge.progressTarget),
  );
}

/// One badge in the grid. Locked badges show their progress.
class BadgeTile extends StatelessWidget {
  const BadgeTile({required this.badge, required this.onTap, super.key});

  final GymBadge badge;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return AppCard(
      onTap: onTap,
      padding: const EdgeInsetsDirectional.all(AppSpacing.md),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        spacing: AppSpacing.sm,
        children: [
          BadgeEmblem(badge: badge),
          Text(badge.name, style: textTheme.titleMedium),
          Text(
            badge.description,
            style: textTheme.bodySmall?.copyWith(
              color: AppColors.onSurfaceVariant,
            ),
          ),
          if (!badge.isEarned)
            LinearProgressIndicator(
              backgroundColor: AppColors.surfaceElevated,
              value: badge.progress,
              borderRadius: AppRadii.sm,
            ),
          Text(
            badgeStatus(context, badge),
            style: textTheme.labelMedium?.tabular.copyWith(
              color: badge.isEarned
                  ? AppColors.successForeground
                  : AppColors.onSurfaceVariant,
            ),
          ),
        ],
      ),
    );
  }
}

/// The round emblem: brand colors once earned, a lock while locked.
class BadgeEmblem extends StatelessWidget {
  const BadgeEmblem({required this.badge, super.key});

  final GymBadge badge;

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: BoxDecoration(
        color: badge.isEarned
            ? AppColors.primaryTint
            : AppColors.surfaceElevated,
        shape: BoxShape.circle,
      ),
      child: Padding(
        padding: const EdgeInsetsDirectional.all(AppSpacing.md),
        child: Icon(
          badge.isEarned ? badgeIcon(badge.iconKey) : Symbols.lock,
          color: badge.isEarned ? AppColors.accent : AppColors.outline,
        ),
      ),
    );
  }
}
