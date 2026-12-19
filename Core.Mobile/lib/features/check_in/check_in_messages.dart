import 'package:flutter/widgets.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';

/// What to do after a refusal. The refused screen turns it into a button.
enum RefusalNextStep { scanAgain, openLocationSettings, goHome }

/// The texts for one refusal: a title, the reason and the next step.
class RefusalMessage {
  const RefusalMessage({
    required this.title,
    required this.message,
    required this.actionLabel,
    required this.nextStep,
  });

  final String title;
  final String message;
  final String actionLabel;
  final RefusalNextStep nextStep;
}

/// Maps each refusal to its texts. [checkedInAtTime] is today's accepted
/// check-in time, already formatted, from `GET /check-ins/status` (an error
/// has no payload). Without it the "already today" message leaves it out.
RefusalMessage refusalMessage(
  AppLocalizations l10n,
  CheckInRefusal refusal, {
  String? checkedInAtTime,
}) {
  return switch (refusal) {
    CheckInRefusal.locationDenied => RefusalMessage(
      title: l10n.checkInLocationDeniedTitle,
      message: l10n.checkInLocationDeniedMessage,
      actionLabel: l10n.checkInOpenLocationSettings,
      nextStep: RefusalNextStep.openLocationSettings,
    ),
    CheckInRefusal.tooFar => RefusalMessage(
      title: l10n.checkInTooFarTitle,
      message: l10n.checkInTooFarMessage,
      actionLabel: l10n.checkInScanAgain,
      nextStep: RefusalNextStep.scanAgain,
    ),
    CheckInRefusal.qrInvalid => RefusalMessage(
      title: l10n.checkInQrInvalidTitle,
      message: l10n.checkInQrInvalidMessage,
      actionLabel: l10n.checkInScanAgain,
      nextStep: RefusalNextStep.scanAgain,
    ),
    CheckInRefusal.alreadyToday => RefusalMessage(
      title: l10n.checkInAlreadyTodayTitle,
      message: checkedInAtTime == null
          ? l10n.checkInAlreadyTodayMessage
          : l10n.checkInAlreadyTodayAtMessage(checkedInAtTime),
      actionLabel: l10n.checkInBackHome,
      nextStep: RefusalNextStep.goHome,
    ),
  };
}

/// A check-in time in the app's language, in local time, with Western digits
/// (intl uses Arabic-Indic digits for `ar` dates by default).
String formatCheckInTime(BuildContext context, DateTime at) {
  final format = DateFormat.jm(Localizations.localeOf(context).languageCode)
    ..useNativeDigits = false;
  return format.format(at.toLocal());
}
