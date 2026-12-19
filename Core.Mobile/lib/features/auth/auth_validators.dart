import 'package:gymhive/l10n/generated/app_localizations.dart';

String? requiredField(AppLocalizations l10n, String? value) =>
    (value == null || value.trim().isEmpty) ? l10n.validationRequired : null;

String? emailField(AppLocalizations l10n, String? value) {
  final missing = requiredField(l10n, value);
  if (missing != null) return missing;
  final ok = RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$').hasMatch(value!.trim());
  return ok ? null : l10n.validationEmail;
}
