import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Numbers in the app's language, with Western digits.
NumberFormat pointsNumberFormat(BuildContext context) =>
    NumberFormat.decimalPattern(Localizations.localeOf(context).languageCode);

/// Available points next to lifetime points: only the first can be spent.
class PointsSummaryCard extends StatelessWidget {
  const PointsSummaryCard({required this.points, super.key});

  final MyPoints points;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final numbers = pointsNumberFormat(context);
    return AppCard(
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        spacing: AppSpacing.md,
        children: [
          Expanded(
            child: _Figure(
              label: l10n.pointsAvailable,
              value: l10n.pointsValue(numbers.format(points.balance)),
              hint: l10n.pointsAvailableHint,
              highlight: true,
            ),
          ),
          Expanded(
            child: _Figure(
              label: l10n.pointsLifetime,
              value: numbers.format(points.lifetimePoints),
              hint: l10n.pointsLifetimeHint,
            ),
          ),
        ],
      ),
    );
  }
}

/// The current level and the progress bar to the next one.
class LevelCard extends StatelessWidget {
  const LevelCard({required this.points, super.key});

  final MyPoints points;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final numbers = pointsNumberFormat(context);
    final next = points.nextLevel;
    final muted = textTheme.bodySmall?.copyWith(
      color: AppColors.onSurfaceVariant,
    );

    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.sm,
        children: [
          Text(l10n.pointsLevelTitle, style: muted),
          Text(
            l10n.pointsLevel(
              numbers.format(points.level.number),
              points.level.name,
            ),
            style: textTheme.headlineMedium,
          ),
          LinearProgressIndicator(
            backgroundColor: AppColors.surfaceElevated,
            value: points.levelProgress,
            borderRadius: AppRadii.sm,
          ),
          if (next == null)
            Text(l10n.pointsTopLevel, style: muted)
          else
            Wrap(
              alignment: WrapAlignment.spaceBetween,
              spacing: AppSpacing.md,
              children: [
                Text(
                  l10n.pointsLevelProgress(
                    numbers.format(points.lifetimePoints),
                    numbers.format(next.minLifetimePoints),
                  ),
                  style: muted?.tabular,
                ),
                Text(
                  l10n.pointsToNextLevel(
                    numbers.format(points.pointsToNextLevel ?? 0),
                    numbers.format(next.number),
                  ),
                  style: textTheme.bodySmall?.tabular.copyWith(
                    color: AppColors.accent,
                  ),
                ),
              ],
            ),
        ],
      ),
    );
  }
}

/// This week's visits, the days visited and the weekly bonuses.
class WeekCard extends StatelessWidget {
  const WeekCard({required this.points, required this.today, super.key});

  final MyPoints points;
  final DateTime today;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final numbers = pointsNumberFormat(context);
    final language = Localizations.localeOf(context).languageCode;
    final dayName = DateFormat.E(language)..useNativeDigits = false;
    final muted = textTheme.bodySmall?.copyWith(
      color: AppColors.onSurfaceVariant,
    );

    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            spacing: AppSpacing.md,
            children: [
              Flexible(
                child: Text(
                  l10n.checkInWeekTitle,
                  style: textTheme.titleMedium,
                ),
              ),
              Flexible(
                child: Text(
                  l10n.checkInWeekVisits(
                    numbers.format(points.weekVisits),
                    numbers.format(points.weekTarget),
                  ),
                  textAlign: TextAlign.end,
                  style: textTheme.titleSmall?.tabular,
                ),
              ),
            ],
          ),
          Text(
            l10n.checkInWeekHint(numbers.format(points.weekTarget)),
            style: muted,
          ),
          Row(
            children: [
              for (final day in points.week(today))
                Expanded(
                  child: Semantics(
                    label: day.visited
                        ? l10n.pointsDayVisited(dayName.format(day.date))
                        : l10n.pointsDayNotVisited(dayName.format(day.date)),
                    excludeSemantics: true,
                    child: Column(
                      spacing: AppSpacing.xs,
                      children: [
                        Text(dayName.format(day.date), style: muted),
                        Icon(
                          day.visited
                              ? Symbols.check_circle
                              : Symbols.radio_button_unchecked,
                          color: day.visited
                              ? AppColors.accent
                              : AppColors.outline,
                        ),
                      ],
                    ),
                  ),
                ),
            ],
          ),
          for (final bonus in points.weekBonuses)
            Row(
              spacing: AppSpacing.sm,
              children: [
                Icon(
                  points.weekVisits >= bonus.visits
                      ? Symbols.check_circle
                      : Symbols.lock,
                  size: AppSizes.iconSm,
                  color: points.weekVisits >= bonus.visits
                      ? AppColors.successForeground
                      : AppColors.onSurfaceVariant,
                ),
                Expanded(
                  child: Text(
                    l10n.pointsWeekBonus(numbers.format(bonus.visits)),
                    style: textTheme.bodyMedium,
                  ),
                ),
                Text(
                  l10n.pointsGained(numbers.format(bonus.points)),
                  style: textTheme.titleSmall?.tabular,
                ),
              ],
            ),
        ],
      ),
    );
  }
}

/// The current and the best qualifying-week streak.
class StreakCard extends StatelessWidget {
  const StreakCard({required this.points, super.key});

  final MyPoints points;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return AppCard(
      child: Row(
        spacing: AppSpacing.md,
        children: [
          const Icon(Symbols.local_fire_department, color: AppColors.accent),
          Expanded(
            child: _Figure(
              label: l10n.pointsCurrentStreak,
              value: l10n.streakWeeks(points.streakWeeks),
            ),
          ),
          Expanded(
            child: _Figure(
              label: l10n.pointsBestStreak,
              value: l10n.streakWeeks(points.bestStreakWeeks),
            ),
          ),
        ],
      ),
    );
  }
}

class _Figure extends StatelessWidget {
  const _Figure({
    required this.label,
    required this.value,
    this.hint,
    this.highlight = false,
  });

  final String label;
  final String value;
  final String? hint;
  final bool highlight;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    final muted = textTheme.bodySmall?.copyWith(
      color: AppColors.onSurfaceVariant,
    );
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(label, style: muted),
        Text(
          value,
          style: textTheme.headlineMedium?.tabular.copyWith(
            color: highlight ? AppColors.accent : null,
          ),
        ),
        if (hint != null) Text(hint!, style: muted),
      ],
    );
  }
}
