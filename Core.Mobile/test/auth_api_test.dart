import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';

import 'support/fake_http.dart';

/// The auth routes in native mode, against a fake network.
void main() {
  late FakeHttpAdapter adapter;
  late AuthApi api;

  AuthApi build(ResponseBody Function(RequestOptions) respond) {
    adapter = FakeHttpAdapter(respond);
    return AuthApi(
      createApiDio(
        baseUrl: 'http://api.test',
        tokens: InMemoryTokenProvider(),
        language: () => 'en',
        adapter: adapter,
        headers: const {'X-Client': 'native'},
      ),
    );
  }

  Map<String, Object?> pair([Map<String, Object?> extra = const {}]) => ok({
    'accessToken': 'access-1',
    'refreshToken': 'refresh-1',
    'mustChangeCredentials': false,
    'mustChangePassword': false,
    ...extra,
  });

  test(
    'every auth call says it is a native client and sends no bearer token',
    () async {
      api = build((_) => jsonBody(200, pair()));
      await api.refresh('refresh-0');
      await api.switchWorkspace('refresh-0', 'gym-1');

      expect(adapter.requests, hasLength(2));
      for (final request in adapter.requests) {
        expect(request.headers['X-Client'], 'native');
        expect(request.headers.containsKey('Authorization'), isFalse);
      }
      expect(adapter.requests.map((r) => r.path), [
        '/api/v1/Auth/refresh',
        '/api/v1/Auth/switch-workspace',
      ]);
    },
  );

  test('an answer without tokens is unreadable, and the refresh token is not in the error', () async {
    api = build((_) => jsonBody(200, ok({'unexpected': true})));

    await expectLater(
      api.refresh('refresh-secret'),
      throwsA(
        isA<ApiException>()
            .having((e) => e.kind, 'kind', ApiFailureKind.unreadable)
            .having(
              (e) => e.toString(),
              'text',
              isNot(contains('refresh-secret')),
            ),
      ),
    );
  });
}
