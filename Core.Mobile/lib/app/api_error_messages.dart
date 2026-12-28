import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';

/// The text to show for a failed API call, in the app's language (S0.10).
///
/// Takes any caught [error], so features need no import from the API core. The codes and texts are listed in
/// `docs/gym/error-codes.md`; an unknown code gives the general error, never the API's English message.
String apiErrorMessage(AppLocalizations l10n, Object error) {
  if (error is! ApiException) return l10n.errorMessage;
  if (error.kind == ApiFailureKind.network) return l10n.offlineMessage;
  return switch (error.code) {
    'Gym.InvalidJoinCode' => l10n.joinErrorInvalidCode,
    'Booking.SessionFull' => l10n.bookErrorFull,
    'CheckIn.TooFar' => l10n.checkInTooFarMessage,
    'Challenge.NotActive' => l10n.apiErrorChallengeNotActive,
    'Shop.OutOfStock' => l10n.apiErrorShopOutOfStock,
    'Comment.ReplyTooDeep' => l10n.apiErrorCommentReplyTooDeep,
    'Partner.RequestPending' => l10n.apiErrorPartnerRequestPending,
    'Report.AlreadyReported' => l10n.apiErrorReportAlreadyReported,
    'Workspace.SoleAdmin' => l10n.leaveErrorSoleAdmin,
    'Coach.HasFutureSessions' => l10n.leaveErrorCoachSessions,
    'Assistant.RateLimited' => l10n.assistantErrorRateLimited,
    _ when isTooManyRequests(error) => l10n.apiErrorTooManyRequests,
    _ => l10n.errorMessage,
  };
}

/// The API refused the call because too many were made (429).
bool isTooManyRequests(Object error) =>
    error is ApiException && error.status == 429;
