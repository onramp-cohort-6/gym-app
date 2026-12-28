import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/platform/platform_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/platform/exports.dart'
    show GetMyProfileResponse, SessionResponse;

/// The starter account routes the settings screens use (`generated/platform/`). Every method throws
/// [ApiException] on failure.
///
/// Serves `SettingsRepository` (#81): `account()` is [profile], `changePassword` is [changePassword],
/// `sessions()` is [sessions] and `revokeSession` is [revokeSession]. `PUT /account/profile` is not offered:
/// the starter declares no response type for it, and the member edits the gym profile (`/me/profile`,
/// `GymsApi`) instead.
class AccountApi {
  AccountApi(this._client);

  final PlatformClient _client;

  /// The account fields: name, email, birthday, phone, address. `GET /account/profile`.
  Future<GetMyProfileResponse> profile() => guard(
    () async => requirePayload((await _client.accountGetProfile()).payload),
  );

  /// Changes the password. A wrong current password is a 401 `Auth.InvalidCredentials`; the password policy
  /// is a 422 with field errors.
  Future<void> changePassword({
    required String currentPassword,
    required String newPassword,
  }) async {
    await guard(
      () => _client.userCredentialsChangePassword(
        body: ChangePasswordCommand(
          currentPassword: currentPassword,
          newPassword: newPassword,
        ),
      ),
    );
  }

  /// The keys of the features that are on for the member in the session gym: platform, gym and member switches
  /// combined by the server. Null when the server sends no list. `GET /me/policy`.
  Future<Set<String>?> enabledFeatures() => guard(
    () async =>
        requirePayload((await _client.mePolicyGet()).payload).features?.toSet(),
  );

  /// Emails a new 6-digit verification code. `POST /account/email/resend-verification`: 409
  /// `Email.ResendTooSoon`, `Email.TooManyCodes`, `Email.NotSet`; 403 `Feature.Disabled` while the server cannot
  /// send email. A verified account answers success and gets no email.
  Future<void> resendEmailVerification() async {
    await guard(() => _client.accountLifecycleResendEmailVerification());
  }

  /// Confirms the email with that code. `POST /account/email/verify`: 401 `Auth.InvalidVerificationCode` for a wrong
  /// or expired code.
  Future<void> verifyEmail(String code) async {
    await guard(
      () => _client.accountLifecycleVerifyEmailCode(
        body: VerifyEmailCodeCommand(code: code),
      ),
    );
  }

  /// The member's signed-in devices, the current one marked.
  Future<List<SessionResponse>> sessions() => guard(
    () async =>
        requirePayload((await _client.accountSessionsGetSessions()).payload),
  );

  /// Signs one device out.
  Future<void> revokeSession(String sessionId) async {
    await guard(
      () => _client.accountSessionsRevokeSession(sessionId: sessionId),
    );
  }
}

final accountApiProvider = Provider<AccountApi>(
  (ref) => AccountApi(ref.watch(platformApiProvider).platform),
);

extension SessionResponseDates on SessionResponse {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);
  DateTime get expiresAtUtc => parseApiTimestamp(expiresAt);
}
