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
