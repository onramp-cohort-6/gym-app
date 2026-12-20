import 'package:gymhive/features/settings/settings_models.dart';

/// The account calls: `GET /account/profile`, `POST /users/me/change-password`,
/// `GET /account/sessions`, `DELETE /account/sessions/{sessionId}`.
abstract interface class SettingsRepository {
  Future<AccountInfo> account();

  /// Throws [PasswordException].
  Future<void> changePassword({
    required String currentPassword,
    required String newPassword,
  });

  Future<List<SessionInfo>> sessions();

  /// Signs the other device out at once.
  Future<void> revokeSession(String sessionId);
}

/// Stands in for the API. The current password `wrong-password` is refused;
/// anything else is accepted.
class FakeSettingsRepository implements SettingsRepository {
  FakeSettingsRepository({
    this.latency = const Duration(milliseconds: 600),
    DateTime? now,
  }) : _sessions = [
         SessionInfo(
           sessionId: 's1',
           createdAt: (now ?? DateTime.now()).subtract(
             const Duration(minutes: 5),
           ),
           isCurrent: true,
           userAgent: 'Mozilla/5.0 (Linux; Android 15; Pixel 9)',
         ),
         SessionInfo(
           sessionId: 's2',
           createdAt: (now ?? DateTime.now()).subtract(const Duration(days: 2)),
           isCurrent: false,
           userAgent: 'Mozilla/5.0 (Linux; Android 14; Tablet)',
         ),
         SessionInfo(
           sessionId: 's3',
           createdAt: (now ?? DateTime.now()).subtract(const Duration(days: 9)),
           isCurrent: false,
           isSuspicious: true,
           userAgent: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)',
         ),
       ];

  final Duration latency;
  List<SessionInfo> _sessions;

  /// The password of the last successful change, so tests can check it.
  String? lastNewPassword;

  @override
  Future<AccountInfo> account() async {
    await Future<void>.delayed(latency);
    return const AccountInfo(
      email: 'alex.kareem@example.com',
      username: 'alexkareem',
    );
  }

  @override
  Future<void> changePassword({
    required String currentPassword,
    required String newPassword,
  }) async {
    await Future<void>.delayed(latency);
    if (currentPassword == 'wrong-password') {
      throw const PasswordException(PasswordFailure.wrongCurrent);
    }
    lastNewPassword = newPassword;
  }

  @override
  Future<List<SessionInfo>> sessions() async {
    await Future<void>.delayed(latency);
    return List.unmodifiable(_sessions);
  }

  @override
  Future<void> revokeSession(String sessionId) async {
    await Future<void>.delayed(latency);
    _sessions = [
      for (final s in _sessions)
        if (s.sessionId != sessionId) s,
    ];
  }
}
