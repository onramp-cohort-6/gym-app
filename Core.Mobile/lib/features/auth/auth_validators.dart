import 'package:gymhive/app/password_rules.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';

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

/// The API's username rule: 3 to 50 letters, digits, dots, underscores or hyphens.
String? usernameField(AppLocalizations l10n, String? value) {
  final missing = requiredField(l10n, value);
  if (missing != null) return missing;
  final ok = RegExp(r'^[A-Za-z0-9._-]{3,50}$').hasMatch(value!.trim());
  return ok ? null : l10n.authErrorUsernameInvalid;
}

/// The 6-digit code from the reset email.
String? resetCodeField(AppLocalizations l10n, String? value) {
  final missing = requiredField(l10n, value);
  if (missing != null) return missing;
  return value!.length == resetCodeLength ? null : l10n.validationResetCode;
}

const resetCodeLength = 6;

String? repeatPasswordField(
  AppLocalizations l10n,
  String? value, {
  required String password,
}) {
  if (value == null || value.isEmpty) return l10n.validationRequired;
  return value == password ? null : l10n.passwordMismatch;
}
