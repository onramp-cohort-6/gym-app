import 'dart:ui' show Locale, PlatformDispatcher;

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart'
    show TargetPlatform, defaultTargetPlatform, kReleaseMode;
import 'package:flutter/widgets.dart' show basicLocaleListResolution;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart'
    show sessionTokensProvider;
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';
import 'package:gymhive/infrastructure/api/generated/platform/platform_api.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';

/// The API origin, without `/api/v1` (every generated path starts with it). Set it with
/// `--dart-define=API_BASE_URL=...`. The default reaches an API on the developer's machine from the Android
/// emulator over plain http, which only debug builds allow (`android/app/src/debug`).
const apiBaseUrl = String.fromEnvironment(
  'API_BASE_URL',
  defaultValue: 'http://10.0.2.2:5121',
);

/// The base URL to use, refused when it is not https in a release build: a release build made without
/// `API_BASE_URL` would otherwise aim at the development address over plain http.
String checkApiBaseUrl(String url, {bool release = kReleaseMode}) {
  if (release && !url.startsWith('https://')) {
    throw StateError(
      'A release build needs --dart-define=API_BASE_URL=https://<api origin>.',
    );
  }
  return url;
}

/// The `User-Agent` of every API call. The server keeps it on the session.
String appUserAgent(TargetPlatform platform) =>
    'GYMHIVE (${platform == TargetPlatform.iOS ? 'iPhone' : 'Android'})';

/// Gives the access token sent as `Authorization: Bearer`.
abstract interface class TokenProvider {
  /// The current access token, or null when signed out.
  Future<String?> accessToken();
}

/// Keeps the access token in memory only. Used by tests and, left empty, by [anonymousDioProvider]; the signed-in app
/// uses `SessionTokens` (secure storage and refresh).
class InMemoryTokenProvider implements TokenProvider {
  String? _token;

  void set(String? token) => _token = token;

  @override
  Future<String?> accessToken() async => _token;
}

/// The tokens of the signed-in member: renewed by themselves, the refresh token kept in secure storage.
final tokenProviderProvider = Provider<TokenProvider>(
  (ref) => ref.watch(sessionTokensProvider),
);

/// The language the API should answer in: the one the member chose, else the one the app shows for the device
/// languages (the same resolution Flutter applies).
String apiLanguage(Locale? chosen) {
  final locale =
      chosen ??
      basicLocaleListResolution(
        PlatformDispatcher.instance.locales,
        AppLocalizations.supportedLocales,
      );
  return locale.languageCode;
}

/// Builds the Dio every API call goes through: base URL, timeouts, the token and language headers, and the
/// envelope check. [adapter] replaces the network in tests.
Dio createApiDio({
  required String baseUrl,
  required TokenProvider tokens,
  required String Function() language,
  HttpClientAdapter? adapter,
  Map<String, Object?> headers = const {},
}) {
  final dio = Dio(
    BaseOptions(
      baseUrl: baseUrl,
      connectTimeout: const Duration(seconds: 15),
      sendTimeout: const Duration(seconds: 30),
      receiveTimeout: const Duration(seconds: 30),
      headers: headers,
    ),
  );
  if (adapter != null) dio.httpClientAdapter = adapter;
  dio.interceptors
    ..add(_HeadersInterceptor(tokens, language))
    ..add(_RenewInterceptor(dio, tokens))
    ..add(const _EnvelopeInterceptor());
  return dio;
}

final dioProvider = Provider<Dio>((ref) {
  final dio = createApiDio(
    baseUrl: checkApiBaseUrl(apiBaseUrl),
    tokens: ref.watch(tokenProviderProvider),
    language: () => apiLanguage(ref.read(localeProvider)),
  );
  ref.onDispose(dio.close);
  return dio;
});

/// For the anonymous routes: no token is read, so nothing is renewed, retried
/// or signed out, whatever the session is.
final anonymousDioProvider = Provider<Dio>((ref) {
  final dio = createApiDio(
    baseUrl: checkApiBaseUrl(apiBaseUrl),
    tokens: InMemoryTokenProvider(),
    language: () => apiLanguage(ref.read(localeProvider)),
  );
  ref.onDispose(dio.close);
  return dio;
});

/// The generated client. Only the API files in `lib/infrastructure/api/` read it; features read those.
final gymApiProvider = Provider<GymApi>(
  (ref) => GymApi(ref.watch(dioProvider)),
);

/// The generated client for the starter routes the app uses, on the same [dioProvider].
final platformApiProvider = Provider<PlatformApi>(
  (ref) => PlatformApi(ref.watch(dioProvider)),
);

class _HeadersInterceptor extends Interceptor {
  _HeadersInterceptor(this._tokens, this._language);

  final TokenProvider _tokens;
  final String Function() _language;

  @override
  Future<void> onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    try {
      final token = await _tokens.accessToken();
      if (token != null && token.isNotEmpty) {
        options.headers['Authorization'] = 'Bearer $token';
      }
      options.headers['Accept-Language'] = _language();
      // Dart's own user agent names no device, so the signed-in devices list could not name this phone.
      options.headers['User-Agent'] = appUserAgent(defaultTargetPlatform);
      handler.next(options);
    } on Object catch (error, stackTrace) {
      // The request never left the app: no network for a renewal, or the token could not be read.
      handler.reject(
        DioException(
          requestOptions: options,
          error: error is ApiException
              ? error
              : ApiException(
                  kind: ApiFailureKind.client,
                  message: error.runtimeType.toString(),
                ),
          stackTrace: stackTrace,
        ),
      );
    }
  }
}

/// A 401 on a request that carried a token: renew the session once and send the request again. The session
/// ends only when the API refuses the renewal itself (`SessionTokens.expired`), never because of one 401.
class _RenewInterceptor extends Interceptor {
  _RenewInterceptor(this._dio, this._tokens);

  static const _retried = 'renewed';

  final Dio _dio;
  final TokenProvider _tokens;

  @override
  Future<void> onError(
    DioException err,
    ErrorInterceptorHandler handler,
  ) async {
    final tokens = _tokens;
    final request = err.requestOptions;
    final sent = request.headers['Authorization'];
    if (tokens is! RefreshableTokenProvider ||
        err.response?.statusCode != 401 ||
        sent is! String ||
        request.extra[_retried] == true ||
        // A wrong verification code answers 401 too. Sending it again would use
        // a second of the few guesses the server allows.
        ApiException.fromDio(err).code == 'Auth.InvalidVerificationCode') {
      return handler.next(err);
    }
    try {
      final rejected = sent.startsWith('Bearer ') ? sent.substring(7) : null;
      if (!await tokens.refreshAfterRejection(rejected)) {
        return handler.next(err);
      }
      request.extra[_retried] = true;
      // The headers interceptor puts the new token in.
      request.headers.remove('Authorization');
      handler.resolve(await _dio.fetch<Object?>(request));
    } on DioException catch (error) {
      handler.reject(error);
    } on ApiException catch (error) {
      handler.reject(DioException(requestOptions: request, error: error));
    }
  }
}

/// A 200 whose envelope says `status: false` is a failure too.
class _EnvelopeInterceptor extends Interceptor {
  const _EnvelopeInterceptor();

  @override
  void onResponse(
    Response<dynamic> response,
    ResponseInterceptorHandler handler,
  ) {
    final body = response.data;
    if (body is Map && body['status'] == false) {
      handler.reject(
        DioException.badResponse(
          statusCode: response.statusCode ?? 200,
          requestOptions: response.requestOptions,
          response: response,
        ).copyWith(error: ApiException.fromBody(response.statusCode, body)),
      );
      return;
    }
    handler.next(response);
  }
}
