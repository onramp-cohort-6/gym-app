import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

/// Ranks and points in the app's language, with Western digits.
String formatNumber(BuildContext context, int value) =>
    NumberFormat.decimalPattern(Localizations.localeOf(context).languageCode)
        .format(value);
