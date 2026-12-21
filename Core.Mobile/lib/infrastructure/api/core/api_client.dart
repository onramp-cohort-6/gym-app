import 'dart:ui' show Locale, PlatformDispatcher;

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart' show kReleaseMode;
import 'package:flutter/widgets.dart' show basicLocaleListResolution;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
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

/// Gives the access token sent as `Authorization: Bearer`.
abstract interface class TokenProvider {
  /// The current access token, or null when signed out.
  Future<String?> accessToken();
}

/// Keeps the access token in memory only, so it is gone when the app closes.
// TODO(auth): the sign-in item replaces this with secure storage and token refresh (the refresh token is an
// HttpOnly cookie today; how the app refreshes is still open).
class InMemoryTokenProvider implements TokenProvider {
  String? _token;

  void set(String? token) => _token = token;

  @override
  Future<String?> accessToken() async => _token;
}

final tokenProviderProvider = Provider<TokenProvider>(
  (ref) => InMemoryTokenProvider(),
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
}) {
  final dio = Dio(
    BaseOptions(
      baseUrl: baseUrl,
      connectTimeout: const Duration(seconds: 15),
      sendTimeout: const Duration(seconds: 30),
      receiveTimeout: const Duration(seconds: 30),
    ),
  );
  if (adapter != null) dio.httpClientAdapter = adapter;
  dio.interceptors
    ..add(_HeadersInterceptor(tokens, language))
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
      handler.next(options);
    } on Object catch (error, stackTrace) {
      // Not a network problem: the request never left the app.
      handler.reject(
        DioException(
          requestOptions: options,
          error: ApiException(
            kind: ApiFailureKind.client,
            message: error.runtimeType.toString(),
          ),
          stackTrace: stackTrace,
        ),
      );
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
