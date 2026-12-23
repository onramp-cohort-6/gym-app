import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 19: an accepted check-in. Every number comes from the server.
class CheckInSuccessView extends StatelessWidget {
  const CheckInSuccessView({
    required this.result,
    required this.onDone,
    required this.onViewPoints,
    required this.onViewBadges,
    super.key,
  });

  final CheckInResult result;
  final VoidCallback onDone;
  final VoidCallback onViewPoints;
  final VoidCallback onViewBadges;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final numbers = NumberFormat.decimalPattern(
      Localizations.localeOf(context).languageCode,
    );
    String gained(int points) => points >= 0
        ? l10n.pointsGained(numbers.format(points))
        : l10n.pointsLost(numbers.format(-points));

    return ListView(
      padding: const EdgeInsetsDirectional.all(AppSpacing.page),
      children: [
        const Icon(
          Symbols.verified,
          size: AppSizes.iconLg,
          color: AppColors.successForeground,
        ),
        const SizedBox(height: AppSpacing.sm),
        Text(
          l10n.checkInSuccessTitle,
          textAlign: TextAlign.center,
          style: textTheme.headlineLarge,
        ),
        Text(
          l10n.checkInVerified,
          textAlign: TextAlign.center,
          style: textTheme.bodyMedium?.copyWith(
            color: AppColors.onSurfaceVariant,
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        AppCard(
          child: Row(
            children: [
              Expanded(
                child: _Stat(
                  label: l10n.checkInEarnedToday,
                  value: gained(result.pointsEarned),
                  highlight: true,
                ),
              ),
              Expanded(
                child: _Stat(
                  label: l10n.checkInBalance,
                  value: l10n.pointsValue(numbers.format(result.balance)),
                ),
              ),
            ],
          ),
        ),
        if (result.breakdown.isNotEmpty) ...[
          const SizedBox(height: AppSpacing.md),
          AppCard(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              spacing: AppSpacing.sm,
              children: [
                Text(l10n.checkInBreakdownTitle, style: textTheme.titleMedium),
                for (final line in result.breakdown)
                  Row(
                    spacing: AppSpacing.md,
                    children: [
                      Expanded(
                        child: Text(line.label, style: textTheme.bodyMedium),
                      ),
                      Text(
                        gained(line.points),
                        style: textTheme.titleSmall?.tabular,
                      ),
                    ],
                  ),
              ],
            ),
          ),
        ],
        const SizedBox(height: AppSpacing.md),
        AppCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            spacing: AppSpacing.sm,
            children: [
              Row(
                spacing: AppSpacing.md,
                children: [
                  Expanded(
                    child: Text(
                      l10n.checkInWeekTitle,
                      style: textTheme.titleMedium,
                    ),
                  ),
                  Text(
                    l10n.checkInWeekVisits(
                      numbers.format(result.weekVisits),
                      numbers.format(result.weekTarget),
                    ),
                    style: textTheme.titleSmall?.tabular,
                  ),
                ],
              ),
              LinearProgressIndicator(
                backgroundColor: AppColors.surfaceElevated,
                value: result.weekTarget == 0
                    ? 0
                    : (result.weekVisits / result.weekTarget).clamp(0, 1),
                borderRadius: AppRadii.sm,
              ),
              Text(
                l10n.checkInWeekHint(numbers.format(result.weekTarget)),
                style: textTheme.bodySmall?.copyWith(
                  color: AppColors.onSurfaceVariant,
                ),
              ),
              const Divider(height: AppSpacing.lg),
              Row(
                spacing: AppSpacing.sm,
                children: [
                  const Icon(
                    Symbols.local_fire_department,
                    color: AppColors.accent,
                  ),
                  Expanded(
                    child: Text(
                      l10n.checkInStreak,
                      style: textTheme.bodyMedium,
                    ),
                  ),
                  Text(
                    l10n.streakWeeks(result.streakWeeks),
                    style: textTheme.titleSmall?.tabular,
                  ),
                ],
              ),
            ],
          ),
        ),
        for (final badge in result.newBadges) ...[
          const SizedBox(height: AppSpacing.md),
          AppCard(
            onTap: onViewBadges,
            child: Row(
              spacing: AppSpacing.md,
              children: [
                const Icon(Symbols.military_tech, color: AppColors.accent),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        l10n.checkInBadgeUnlocked,
                        style: textTheme.bodySmall?.copyWith(
                          color: AppColors.onSurfaceVariant,
                        ),
                      ),
                      Text(badge.name, style: textTheme.titleMedium),
                    ],
                  ),
                ),
                const Icon(Symbols.chevron_forward),
              ],
            ),
          ),
        ],
        const SizedBox(height: AppSpacing.xl),
        AppButton(label: l10n.done, onPressed: onDone),
        const SizedBox(height: AppSpacing.sm),
        AppButton(
          label: l10n.checkInViewPoints,
          variant: AppButtonVariant.secondary,
          onPressed: onViewPoints,
        ),
      ],
    );
  }
}

class _Stat extends StatelessWidget {
  const _Stat({
    required this.label,
    required this.value,
    this.highlight = false,
  });

  final String label;
  final String value;
  final bool highlight;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          label,
          style: textTheme.bodySmall?.copyWith(
            color: AppColors.onSurfaceVariant,
          ),
        ),
        Text(
          value,
          style: textTheme.headlineMedium?.tabular.copyWith(
            color: highlight ? AppColors.accent : null,
          ),
        ),
      ],
    );
  }
}
