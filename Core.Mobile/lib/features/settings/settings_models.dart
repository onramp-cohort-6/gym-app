/// The global account, shown on Account and security. Shaped like the profile
/// of the starter's `GET /account/profile`.
class AccountInfo {
  const AccountInfo({required this.email, required this.username});

  final String email;
  final String username;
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

/// Why changing the password failed.
enum PasswordFailure { wrongCurrent, network }

class PasswordException implements Exception {
  const PasswordException(this.failure);
  final PasswordFailure failure;
}
