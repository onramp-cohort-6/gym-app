import 'package:gymhive/infrastructure/api/membership_api.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

String _language(BuildContext context) =>
    Localizations.localeOf(context).languageCode;

/// An amount such as "1,360.00". The API sends no currency with it.
String membershipAmount(BuildContext context, num amount) =>
    NumberFormat.decimalPatternDigits(
      locale: _language(context),
      decimalDigits: 2,
    ).format(amount);

/// A day on the gym's calendar, never moved to the phone's time zone.
String membershipDay(BuildContext context, GymDate date) =>
    DateFormat.yMMMd(_language(context))
        .format(DateTime(date.year, date.month, date.day));

/// The day of a UTC time, in the phone's time zone.
String membershipPaidDay(BuildContext context, DateTime utc) =>
    DateFormat.yMMMd(_language(context)).format(utc.toLocal());
