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

/// The auth routes in native mode (`X-Client: native`: the refresh token travels in the body, never a cookie).
/// Every method throws [ApiException] on failure.
///
/// Hand-written, because the API declares no body for these answers (the web and native bodies differ), so the
/// generated client has nothing to read them with. Tokens are never logged and never put in an error.
class AuthApi {
  AuthApi(this._dio);

  final Dio _dio;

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
