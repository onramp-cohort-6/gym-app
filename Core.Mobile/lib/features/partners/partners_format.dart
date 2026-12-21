import 'package:gymhive/infrastructure/api/partners_api.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';

/// The level's name, or null when the member set none or the app does not know
/// it.
String? levelLabel(AppLocalizations l10n, ExperienceLevel? level) =>
    switch (level) {
      ExperienceLevel.beginner => l10n.partnersBeginner,
      ExperienceLevel.intermediate => l10n.partnersIntermediate,
      ExperienceLevel.advanced => l10n.partnersAdvanced,
      _ => null,
    };

const List<DayOfWeek> _weekdays = [
  DayOfWeek.monday,
  DayOfWeek.tuesday,
  DayOfWeek.wednesday,
  DayOfWeek.thursday,
  DayOfWeek.friday,
  DayOfWeek.saturday,
  DayOfWeek.sunday,
];

/// The app's localizations give Arabic dates Arabic-Indic digits; the app
/// shows 0-9 in both languages.
DateFormat westernDigits(DateFormat format) => format..useNativeDigits = false;

/// One line per time range: "Mon, Wed · 6:00 PM – 7:30 PM". The times are the
/// gym's wall clock, so they are never converted to the phone's zone.
List<String> trainingTimeLines(
  AppLocalizations l10n,
  String language,
  List<PreferredTimeSlot> slots,
) {
  final dayName = DateFormat.E(language);
  final clock = westernDigits(DateFormat.jm(language));
  // 5 January 2026 is a Monday.
  String day(int index) => dayName.format(DateTime.utc(2026, 1, 5 + index));
  String time(GymTime t) =>
      clock.format(DateTime.utc(2026, 1, 5, t.hour, t.minute));

  final daysByRange = <String, List<int>>{};
  for (final slot in slots) {
    final index = _weekdays.indexOf(slot.day);
    if (index < 0) continue;
    final range = l10n.partnersTimeRange(
      time(slot.fromTime),
      time(slot.toTime),
    );
    daysByRange.putIfAbsent(range, () => []).add(index);
  }
  return [
    for (final MapEntry(key: range, value: days) in daysByRange.entries)
      '${(days..sort()).map(day).join(l10n.partnersListSeparator)} · $range',
  ];
}
