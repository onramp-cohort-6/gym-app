import 'package:gymhive/features/settings/settings_models.dart';
import 'package:gymhive/infrastructure/api/account_api.dart';

/// The account calls: `GET /account/profile`, `POST /users/me/change-password`,
/// `GET /account/sessions`, `DELETE /account/sessions/{sessionId}`. The app uses
/// [RealSettingsRepository]; the fake lives in the tests.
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

/// The account over the API.
class RealSettingsRepository implements SettingsRepository {
  RealSettingsRepository(this._account);

  final AccountApi _account;

  @override
  Future<AccountInfo> account() async {
    final dto = await _account.profile();
    return AccountInfo(
      email: dto.email ?? '',
      name: [
        dto.firstName,
        dto.lastName,
      ].map((part) => part.trim()).where((part) => part.isNotEmpty).join(' '),
    );
  }

  @override
  Future<void> changePassword({
    required String currentPassword,
    required String newPassword,
  }) async {
    try {
      await _account.changePassword(
        currentPassword: currentPassword,
        newPassword: newPassword,
      );
    } on ApiException catch (error) {
      if (error.kind == ApiFailureKind.network) {
        throw const PasswordException(PasswordFailure.offline);
      }
      if (error.code == 'Auth.InvalidCredentials') {
        throw const PasswordException(PasswordFailure.wrongCurrent);
      }
      final rules = _brokenRules(error);
      throw PasswordException(
        rules.isEmpty ? PasswordFailure.unknown : PasswordFailure.refused,
        rules: rules,
      );
    }
  }

  @override
  Future<List<SessionInfo>> sessions() async {
    final sessions = await _account.sessions();
    return [
      for (final s in sessions)
        SessionInfo(
          sessionId: s.sessionId,
          createdAt: s.createdAtUtc.toLocal(),
          isCurrent: s.isCurrentSession,
          userAgent: s.userAgent,
          isSuspicious: s.isSuspicious,
        ),
    ];
  }

  @override
  Future<void> revokeSession(String sessionId) =>
      _account.revokeSession(sessionId);

  static const _rules = {
    'Password.TooShort': PasswordRule.tooShort,
    'Password.TooLong': PasswordRule.tooLong,
    'Password.NoUppercase': PasswordRule.uppercase,
    'Password.NoLowercase': PasswordRule.lowercase,
    'Password.NoDigit': PasswordRule.digit,
    'Password.NoSpecial': PasswordRule.special,
    'Auth.PasswordUnchanged': PasswordRule.unchanged,
  };

  /// Each field message of the server starts with its code (`Password.NoDigit: ...`). Only the code is read: the
  /// text is English.
  static Set<PasswordRule> _brokenRules(ApiException error) => {
    for (final messages in error.fieldErrors.values)
      for (final message in messages) ?_rules[message.split(':').first.trim()],
  };
}
