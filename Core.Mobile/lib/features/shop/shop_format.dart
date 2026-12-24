import 'package:flutter/widgets.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';

String _language(BuildContext context) =>
    Localizations.localeOf(context).languageCode;

/// [amount] in the gym's [currency], or a plain number while the gym has none.
String shopMoney(BuildContext context, double amount, String? currency) {
  final format = currency == null
      ? NumberFormat.decimalPatternDigits(
          locale: _language(context),
          decimalDigits: 2,
        )
      : NumberFormat.simpleCurrency(locale: _language(context), name: currency);
  return format.format(amount);
}

/// [points] with its unit, such as "1,940 pts".
String shopPoints(BuildContext context, int points) =>
    AppLocalizations.of(context).pointsValue(shopNumber(context, points));

String shopNumber(BuildContext context, int number) =>
    NumberFormat.decimalPattern(_language(context)).format(number);

/// A UTC [time] in the phone's time zone, such as "Wed, Dec 23, 6:30 PM".
String shopDateTime(BuildContext context, DateTime time) {
  final format = DateFormat.MMMEd(_language(context)).add_jm()
    ..useNativeDigits = false;
  return format.format(time.toLocal());
}
