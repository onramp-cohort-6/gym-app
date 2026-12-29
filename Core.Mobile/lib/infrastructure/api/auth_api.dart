import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/core/session_tokens.dart'
    show NativeSession;

/// A sign-in that needs a second step: the account has two-factor sign-in. There is no second-step screen yet.
class TwoFactorRequired {
  const TwoFactorRequired();
}

/// What a sign-in came to.
enum SignInOutcome { signedIn, twoFactorRequired, passwordChangeRequired }

/// The auth routes in native mode (`X-Client: native`: the refresh token travels in the body, never a cookie).
/// Every method throws [ApiException] on failure.
///
/// Hand-written, because the API declares no body for these answers (the web and native bodies differ), so the
/// generated client has nothing to read them with. Tokens are never logged and never put in an error.
class AuthApi {
  AuthApi(this._dio);

  final Dio _dio;

  /// `POST /auth/login`. [identifier] is an email, a username or a confirmed phone number. Answers a
  /// [NativeSession], or [TwoFactorRequired] for an account with two-factor sign-in. 401 `Auth.InvalidCredentials`,
  /// 403 `Auth.AccountDeactivated`.
  Future<Object> login({
    required String identifier,
    required String password,
  }) => guard(() async {
    final payload = await _post('/api/v1/Auth/login', {
      'identifier': identifier,
      'password': password,
    });
    if (payload['accessToken'] is String) return _session(payload);
    if (payload['mfaChallengeToken'] is String) {
      return const TwoFactorRequired();
    }
    throw const ApiException(kind: ApiFailureKind.unreadable);
  });

  /// `POST /auth/register`: creates the account. No session comes back: sign in afterwards. 403
  /// `Auth.SignUpClosed`, 409 `Auth.EmailAlreadyExists` or `Username.Taken`, 422 field errors.
  Future<void> register({
    required String email,
    required String password,
    required String firstName,
    required String lastName,
    required String username,
  }) => guard(
    () => _post('/api/v1/Auth/register', {
      'email': email,
      'password': password,
      'firstName': firstName,
      'lastName': lastName,
      'username': username,
    }),
  );

  /// `POST /auth/forgot-password`: emails a code. Success for any account; 403 `Feature.Disabled` while the server
  /// cannot send email.
  Future<void> forgotPassword(String identifier) => guard(
    () => _post('/api/v1/Auth/forgot-password', {'identifier': identifier}),
  );

  /// `POST /auth/reset-password`: 401 `Auth.InvalidResetCode`, 422 field errors for the password.
  Future<void> resetPassword({
    required String identifier,
    required String code,
    required String newPassword,
  }) => guard(
    () => _post('/api/v1/Auth/reset-password', {
      'identifier': identifier,
      'code': code,
      'newPassword': newPassword,
    }),
  );

  /// `POST /auth/logout`: ends this session on the server.
  Future<void> logout(String refreshToken) =>
      guard(() => _post('/api/v1/Auth/logout', {'refreshToken': refreshToken}));

  /// `POST /auth/refresh`: a new pair; the old refresh token stops working.
  Future<NativeSession> refresh(String refreshToken) => guard(
    () async => _session(
      await _post('/api/v1/Auth/refresh', {'refreshToken': refreshToken}),
    ),
  );

  /// `POST /auth/switch-workspace`: moves the session to a gym the member belongs to, with a new pair. Go through
  /// `SessionTokens.switchTo` so it does not run beside a refresh.
  Future<NativeSession> switchWorkspace(
    String refreshToken,
    String workspaceId,
  ) => guard(
    () async => _session(
      await _post('/api/v1/Auth/switch-workspace', {
        'refreshToken': refreshToken,
        'workspaceId': workspaceId,
      }),
    ),
  );

  Future<Map<String, Object?>> _post(
    String path,
    Map<String, Object?> body,
  ) async {
    final response = await _dio.post<Object?>(path, data: body);
    final envelope = response.data;
    final payload = envelope is Map ? envelope['payload'] : null;
    return payload is Map ? payload.cast<String, Object?>() : const {};
  }

  NativeSession _session(Map<String, Object?> payload) {
    final access = payload['accessToken'];
    final refresh = payload['refreshToken'];
    if (access is! String || refresh is! String) {
      throw const ApiException(kind: ApiFailureKind.unreadable);
    }
    return NativeSession(
      accessToken: access,
      refreshToken: refresh,
      mustChangeCredentials: payload['mustChangeCredentials'] == true,
      mustChangePassword: payload['mustChangePassword'] == true,
    );
  }
}

/// No access token: the auth calls carry their token in the body.
class _NoAccessToken implements TokenProvider {
  const _NoAccessToken();

  @override
  Future<String?> accessToken() async => null;
}

/// The Dio of the auth calls: native mode, no bearer token, no renewal of its own (a refresh must not wait for a
/// refresh).
final authDioProvider = Provider<Dio>((ref) {
  final dio = createApiDio(
    baseUrl: checkApiBaseUrl(apiBaseUrl),
    tokens: const _NoAccessToken(),
    language: () => apiLanguage(ref.read(localeProvider)),
    headers: const {'X-Client': 'native'},
  );
  ref.onDispose(dio.close);
  return dio;
});

final authApiProvider = Provider<AuthApi>(
  (ref) => AuthApi(ref.watch(authDioProvider)),
);

final refreshTokenStoreProvider = Provider<RefreshTokenStore>(
  (ref) => const SecureRefreshTokenStore(),
);

/// The one holder of the session's tokens. Sign-in, restore, sign-out and gym switch go through it.
final sessionTokensProvider = Provider<SessionTokens>((ref) {
  final api = ref.watch(authApiProvider);
  final tokens = SessionTokens(
    store: ref.watch(refreshTokenStoreProvider),
    refresh: api.refresh,
    switchWorkspace: api.switchWorkspace,
  );
  ref.onDispose(tokens.dispose);
  return tokens;
});

/// Sign-up, password reset, sign-in, restore, gym switch and sign-out over [AuthApi] and the session's tokens. The auth feature reads this, never
/// `core/`.
class SessionApi {
  SessionApi(this._api, this._tokens);

  final AuthApi _api;
  final SessionTokens _tokens;

  /// Fires when the API refused the refresh token: the member must sign in again.
  Stream<void> get expired => _tokens.expired;

  /// Fires when a renewal moved the session to another gym because the member lost theirs (see
  /// `SessionTokens.gymLost`). The request that met it is not sent again.
  Stream<void> get gymLost => _tokens.gymLost;

  /// Creates an account, without a session.
  Future<void> register({
    required String email,
    required String password,
    required String firstName,
    required String lastName,
    required String username,
  }) => _api.register(
    email: email,
    password: password,
    firstName: firstName,
    lastName: lastName,
    username: username,
  );

  /// Emails a password reset code.
  Future<void> forgotPassword(String identifier) =>
      _api.forgotPassword(identifier);

  /// Sets a new password with the emailed code.
  Future<void> resetPassword({
    required String identifier,
    required String code,
    required String newPassword,
  }) => _api.resetPassword(
    identifier: identifier,
    code: code,
    newPassword: newPassword,
  );

  /// Signs in. A two-factor account, or one that must change its password first, gets no session here.
  Future<SignInOutcome> signIn(String identifier, String password) async {
    final result = await _api.login(identifier: identifier, password: password);
    if (result is! NativeSession) return SignInOutcome.twoFactorRequired;
    if (result.mustChangeCredentials || result.mustChangePassword) {
      // Every other call would be refused, so do not keep the session.
      await _api.logout(result.refreshToken).catchError((Object _) {});
      return SignInOutcome.passwordChangeRequired;
    }
    await _tokens.start(result);
    return SignInOutcome.signedIn;
  }

  /// Opens the session kept from the last run. False when there is none or the API refused it; throws
  /// [ApiException] when it could not be tried (no network).
  Future<bool> restore() => _tokens.restore();

  /// Moves the session to another gym; waits for a running refresh.
  Future<void> switchTo(String workspaceId) => _tokens.switchTo(workspaceId);

  /// Ends the session here, and on the server when it can be reached.
  Future<void> signOut() async {
    final token = _tokens.refreshTokenForLogout;
    if (token == null) return;
    try {
      await _api.logout(token);
    } on ApiException {
      // Offline: the token is dropped here anyway.
    }
    await _tokens.clear();
  }
}

final sessionApiProvider = Provider<SessionApi>(
  (ref) =>
      SessionApi(ref.watch(authApiProvider), ref.watch(sessionTokensProvider)),
);
