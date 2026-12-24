import 'package:gymhive/infrastructure/api/challenges_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

String _language(BuildContext context) =>
    Localizations.localeOf(context).languageCode;

/// A number in the app's language, with Western digits.
String challengeNumber(BuildContext context, int value) =>
    NumberFormat.decimalPattern(_language(context)).format(value);

/// A day such as "Dec 31", in the device's time zone.
String challengeDay(BuildContext context, DateTime utc) =>
    DateFormat.MMMd(_language(context)).format(utc.toLocal());

/// Active, or ended.
AppStatusBadge challengeStatusBadge(
  AppLocalizations l10n,
  ChallengeStatus status,
) => status == ChallengeStatus.active
    ? AppStatusBadge(label: l10n.challengesActive, status: AppStatus.success)
    : AppStatusBadge(label: l10n.challengesEnded);
