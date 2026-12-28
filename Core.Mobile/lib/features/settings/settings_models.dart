/// The global account, shown on Account and security: the starter's
/// `GET /account/profile`, which carries no username.
class AccountInfo {
  const AccountInfo({required this.email, required this.name});

  final String email;
  final String name;
}

/// One signed-in device. Shaped like the starter's `SessionResponse`
/// (`GET /account/sessions`); tokens never reach the app.
class SessionInfo {
  const SessionInfo({
    required this.sessionId,
    required this.createdAt,
    required this.isCurrent,
    this.userAgent,
    this.isSuspicious = false,
  });

  final String sessionId;
  final DateTime createdAt;
  final bool isCurrent;
  final String? userAgent;

  /// The advisory rotation signal of the starter. Shown, never acted on.
  final bool isSuspicious;
}

/// A rule of the server's password policy that a new password broke.
enum PasswordRule {
  tooShort,
  tooLong,
  uppercase,
  lowercase,
  digit,
  special,
  unchanged,
}

/// Why changing the password failed.
enum PasswordFailure { wrongCurrent, refused, offline, unknown }

class PasswordException implements Exception {
  const PasswordException(this.failure, {this.rules = const {}});
  final PasswordFailure failure;

  /// The rules the new password broke, when the server [PasswordFailure.refused] it.
  final Set<PasswordRule> rules;
}
