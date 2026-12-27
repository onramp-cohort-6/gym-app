import 'package:flutter/widgets.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart'
    show GymDate, GymTime;
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';

String _language(BuildContext context) =>
    Localizations.localeOf(context).languageCode;

/// The informational price in the gym's currency, or "Included".
String priceText(BuildContext context, Service service) {
  final price = service.price;
  if (price == null) return AppLocalizations.of(context).priceIncluded;
  final digits = price == price.roundToDouble() ? 0 : 2;
  final currency = service.currency;
  return (currency == null
          ? NumberFormat.decimalPatternDigits(
              locale: _language(context),
              decimalDigits: digits,
            )
          : NumberFormat.simpleCurrency(
              locale: _language(context),
              name: currency,
              decimalDigits: digits,
            ))
      .format(price);
}

String dayText(BuildContext context, DateTime date) =>
    DateFormat.MMMEd(_language(context)).format(date);

String timeText(BuildContext context, DateTime date) =>
    DateFormat.jm(_language(context)).format(date);

String dayAndTimeText(BuildContext context, DateTime date) =>
    '${dayText(context, date)} · ${timeText(context, date)}';

String kindText(AppLocalizations l10n, ServiceKind kind) => switch (kind) {
  ServiceKind.groupClass => l10n.serviceKindClass,
  ServiceKind.personal => l10n.serviceKindPersonal,
};

// A gym day and time of day are the gym's wall clock. The DateTime below only carries the calendar fields to the
// formatter; it is never compared with, or converted to, a real instant.
String gymDayText(BuildContext context, GymDate date) =>
    dayText(context, DateTime(date.year, date.month, date.day));

String gymTimeText(BuildContext context, GymTime time) =>
    timeText(context, DateTime(2000, 1, 1, time.hour, time.minute));

String gymDayAndTimeText(BuildContext context, GymDate date, GymTime time) =>
    '${gymDayText(context, date)} · ${gymTimeText(context, time)}';
