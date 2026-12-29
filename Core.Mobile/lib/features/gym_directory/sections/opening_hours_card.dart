import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart' show DateFormat;
import 'package:material_ui/material_ui.dart';

/// The week, Monday first. A day without a range is closed.
class OpeningHoursCard extends StatelessWidget {
  const OpeningHoursCard({required this.ranges, super.key});

  final List<OpeningRange> ranges;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    if (ranges.isEmpty) {
      return Text(l10n.directoryHoursUnknown, style: textTheme.bodyMedium);
    }
    final dayName = DateFormat.EEEE(
      Localizations.localeOf(context).languageCode,
    );
    return Column(
      spacing: AppSpacing.xs,
      children: [
        for (var day = DateTime.monday; day <= DateTime.sunday; day++)
          MergeSemantics(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: AppSpacing.md,
              children: [
                Expanded(
                  // 1 January 2024 was a Monday.
                  child: Text(
                    dayName.format(DateTime(2024, 1, day)),
                    style: textTheme.bodyMedium,
                  ),
                ),
                Flexible(child: _Hours(ranges: _of(day))),
              ],
            ),
          ),
      ],
    );
  }

  List<OpeningRange> _of(int day) => [
    for (final range in ranges)
      if (range.weekday == day) range,
  ]..sort((a, b) => a.opensAt.compareTo(b.opensAt));
}

class _Hours extends StatelessWidget {
  const _Hours({required this.ranges});

  final List<OpeningRange> ranges;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final style = Theme.of(context).textTheme.bodyMedium!.tabular;
    if (ranges.isEmpty) {
      return Text(
        l10n.directoryClosed,
        style: style.copyWith(color: AppColors.onSurfaceVariant),
      );
    }
    return Column(
      crossAxisAlignment: CrossAxisAlignment.end,
      children: [
        for (final range in ranges)
          range.isAllDay
              ? Text(l10n.directoryOpenAllDay, style: style)
              : Text(
                  '${range.opensAt} – ${range.closesAt}',
                  textDirection: TextDirection.ltr,
                  style: style,
                ),
      ],
    );
  }
}
