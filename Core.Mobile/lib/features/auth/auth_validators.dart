import 'package:gymhive/l10n/generated/app_localizations.dart';

/// Shortest password the app asks for before the API has the last word.
/// The real rules come from the API's PasswordPolicy (12 by default).
const passwordMinLength = 12;

String? requiredField(AppLocalizations l10n, String? value) =>
    (value == null || value.trim().isEmpty) ? l10n.validationRequired : null;

String? emailField(AppLocalizations l10n, String? value) {
  final missing = requiredField(l10n, value);
  if (missing != null) return missing;
  final ok = RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$').hasMatch(value!.trim());
  return ok ? null : l10n.validationEmail;
}

String? passwordField(AppLocalizations l10n, String? value) {
  final missing = requiredField(l10n, value);
  if (missing != null) return missing;
  return value!.length >= passwordMinLength
      ? null
      : l10n.validationPasswordMin(passwordMinLength);
}

/// `ddMMyyyy`, a real calendar date in the past.
String? dateOfBirthField(AppLocalizations l10n, String? value) {
  final missing = requiredField(l10n, value);
  if (missing != null) return missing;
  final text = value!.trim();
  if (!RegExp(r'^\d{8}$').hasMatch(text)) return l10n.validationDate;
  final day = int.parse(text.substring(0, 2));
  final month = int.parse(text.substring(2, 4));
  final year = int.parse(text.substring(4));
  final date = DateTime(year, month, day);
  final real = date.day == day && date.month == month && date.year == year;
  return real && date.isBefore(DateTime.now()) && year > 1900
      ? null
      : l10n.validationDate;
}
