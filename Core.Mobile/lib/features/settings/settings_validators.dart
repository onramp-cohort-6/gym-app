import 'package:gymhive/l10n/generated/app_localizations.dart';

/// Shortest password the app asks for before the API has the last word.
/// The real rules come from the API's PasswordPolicy (12 by default).
const newPasswordMinLength = 12;

String? currentPasswordField(AppLocalizations l10n, String? value) =>
    (value == null || value.isEmpty) ? l10n.validationRequired : null;

String? newPasswordField(
  AppLocalizations l10n,
  String? value, {
  required String current,
}) {
  if (value == null || value.isEmpty) return l10n.validationRequired;
  if (value.length < newPasswordMinLength) {
    return l10n.validationPasswordMin(newPasswordMinLength);
  }
  // The API refuses a new password equal to the current one.
  return value == current ? l10n.passwordUnchanged : null;
}

String? confirmPasswordField(
  AppLocalizations l10n,
  String? value, {
  required String next,
}) {
  if (value == null || value.isEmpty) return l10n.validationRequired;
  return value == next ? null : l10n.passwordMismatch;
}

/// A readable device name from a user agent. The text is only a hint: the API
/// does not send a device name.
enum DeviceKind { android, ios, windows, mac, linux, unknown }

DeviceKind deviceKindOf(String? userAgent) {
  final ua = (userAgent ?? '').toLowerCase();
  if (ua.contains('android')) return DeviceKind.android;
  if (ua.contains('iphone') || ua.contains('ipad')) return DeviceKind.ios;
  if (ua.contains('windows')) return DeviceKind.windows;
  if (ua.contains('mac os') || ua.contains('macintosh')) return DeviceKind.mac;
  if (ua.contains('linux')) return DeviceKind.linux;
  return DeviceKind.unknown;
}
