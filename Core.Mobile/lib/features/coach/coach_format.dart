import 'package:flutter/widgets.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';

String _language(BuildContext context) =>
    Localizations.localeOf(context).languageCode;

String _timeOfDay(BuildContext context, String value) {
  final parts = value.split(':');
  final time = DateTime(2000, 1, 1, int.parse(parts[0]), int.parse(parts[1]));
  return (DateFormat.jm(
    _language(context),
  )..useNativeDigits = false).format(time);
}

/// "Mon 6:00 PM – 8:00 PM".
String slotText(BuildContext context, CoachTimeSlot slot) {
  // 1 January 2024 was a Monday.
  final day = DateFormat.E(_language(context))
      .format(DateTime(2024, 1, slot.day));
  return '$day ${_timeOfDay(context, slot.from)} – '
      '${_timeOfDay(context, slot.to)}';
}

String sessionTimeText(BuildContext context, DateTime startsAt) {
  final local = startsAt.toLocal();
  final language = _language(context);
  final day = DateFormat.MMMEd(language)..useNativeDigits = false;
  final time = DateFormat.jm(language)..useNativeDigits = false;
  return '${day.format(local)} · ${time.format(local)}';
}

/// The informational price in the gym's currency, or "Included".
String coachPriceText(BuildContext context, double? price, String currency) {
  if (price == null) return AppLocalizations.of(context).priceIncluded;
  return NumberFormat.simpleCurrency(
    locale: _language(context),
    name: currency,
    decimalDigits: price == price.roundToDouble() ? 0 : 2,
  ).format(price);
}

String goalText(AppLocalizations l10n, CoachGoal goal) => switch (goal) {
  CoachGoal.buildStrength => l10n.coachGoalStrength,
  CoachGoal.improveFitness => l10n.coachGoalFitness,
  CoachGoal.improveMobility => l10n.coachGoalMobility,
};

/// The plan's `goal` in the member's language when it is one the form offers.
String planGoalText(AppLocalizations l10n, String goal) {
  for (final known in CoachGoal.values) {
    if (known.value == goal) return goalText(l10n, known);
  }
  return goal;
}

String experienceText(AppLocalizations l10n, CoachExperience experience) =>
    switch (experience) {
      CoachExperience.beginner => l10n.coachBeginner,
      CoachExperience.intermediate => l10n.coachIntermediate,
      CoachExperience.advanced => l10n.coachAdvanced,
    };

String coachFailureText(AppLocalizations l10n, CoachFailure failure) =>
    switch (failure) {
      CoachFailure.noMatchingSessions => l10n.coachErrorNoSessions,
      CoachFailure.planNotFound => l10n.coachErrorNotFound,
      CoachFailure.planNotDraft => l10n.coachErrorNotDraft,
      CoachFailure.planNotAccepted => l10n.coachErrorNotAccepted,
      CoachFailure.offline => l10n.coachErrorOffline,
    };

/// Why one item was not booked, from the codes of `POST /bookings`.
String bookingErrorText(AppLocalizations l10n, String code) => switch (code) {
  'Booking.SessionFull' => l10n.coachBookingFull,
  'Booking.AlreadyBooked' => l10n.coachBookingAlready,
  'Session.NotBookable' || 'Session.NotFound' => l10n.coachBookingClosed,
  _ => l10n.coachBookingFailed,
};
