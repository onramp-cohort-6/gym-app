import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The current streak and the best streak, in qualifying weeks.
class StreakCard extends StatelessWidget {
  const StreakCard({required this.current, required this.best, super.key});

  final int current;
  final int best;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return AppCard(
      child: Row(
        children: [
          Expanded(
            child: _Figure(
              value: l10n.profileWeeks(current),
              label: l10n.profileCurrentStreak,
            ),
          ),
          Expanded(
            child: _Figure(
              value: l10n.profileWeeks(best),
              label: l10n.profileBestStreak,
            ),
          ),
        ],
      ),
    );
  }
}

class _Figure extends StatelessWidget {
  const _Figure({required this.value, required this.label});

  final String value;
  final String label;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return Semantics(
      label: '$label: $value',
      excludeSemantics: true,
      child: Column(
        children: [
          Text(
            value,
            style: textTheme.headlineSmall!.copyWith(color: AppColors.accent),
          ),
          Text(label, style: textTheme.bodySmall, textAlign: TextAlign.center),
        ],
      ),
    );
  }
}
