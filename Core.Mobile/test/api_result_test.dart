import 'package:dio/dio.dart';
import 'package:flutter/widgets.dart' show Locale;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/idempotency.dart';
import 'package:gymhive/infrastructure/api/core/paging.dart';

import 'support/fake_http.dart';

Dio _dio(FakeHttpAdapter adapter, {String? token, String language = 'en'}) =>
    createApiDio(
      baseUrl: 'http://api.test',
      tokens: InMemoryTokenProvider()..set(token),
      language: () => language,
      adapter: adapter,
    );

Future<ApiException> _failure(ResponseBody answer) async {
  final dio = _dio(FakeHttpAdapter((_) => answer));
  try {
    await guard(() => dio.get<Object?>('/api/v1/x'));
  } on ApiException catch (error) {
    return error;
  }
  fail('Expected an ApiException.');
}

class _BrokenTokens implements TokenProvider {
  @override
  Future<String?> accessToken() => throw StateError('storage locked');
}

void main() {
  group('headers', () {
    test('send the bearer token and the language', () async {
      final adapter = FakeHttpAdapter((_) => jsonBody(200, ok(null)));

      await _dio(
        adapter,
        token: 'abc',
        language: 'ar',
      ).get<Object?>('/api/v1/x');

      final headers = adapter.requests.single.headers;
      expect(headers['Authorization'], 'Bearer abc');
      expect(headers['Accept-Language'], 'ar');
      expect(
        adapter.requests.single.uri.toString(),
        'http://api.test/api/v1/x',
      );
    });

    test('send no Authorization header while signed out', () async {
      final adapter = FakeHttpAdapter((_) => jsonBody(200, ok(null)));

      await _dio(adapter).get<Object?>('/api/v1/x');

      expect(
        adapter.requests.single.headers.containsKey('Authorization'),
        isFalse,
      );
    });

    test('the language is the chosen one, else one the app supports', () {
      expect(apiLanguage(const Locale('ar')), 'ar');
      expect(apiLanguage(const Locale('en')), 'en');
      expect(['en', 'ar'], contains(apiLanguage(null)));
    });
  });

  test('the provider sends the language the member chose', () async {
    final container = ProviderContainer();
    addTearDown(container.dispose);
    final adapter = FakeHttpAdapter((_) => jsonBody(200, ok(null)));
    final dio = container.read(dioProvider)..httpClientAdapter = adapter;

    container.read(localeProvider.notifier).select(const Locale('ar'));
    await dio.get<Object?>('/api/v1/x');

    expect(adapter.requests.single.headers['Accept-Language'], 'ar');
  });

  test('a release build refuses a base URL that is not https', () {
    expect(
      () => checkApiBaseUrl('http://10.0.2.2:5121', release: true),
      throwsStateError,
    );
    expect(
      checkApiBaseUrl('https://api.example.test', release: true),
      'https://api.example.test',
    );
    expect(
      checkApiBaseUrl('http://10.0.2.2:5121', release: false),
      'http://10.0.2.2:5121',
    );
  });

  group('failures', () {
    test(
      'a 422 envelope keeps the code, the message and the field errors',
      () async {
        final error = await _failure(
          jsonBody(422, {
            'status': false,
            'message': 'Validation failed.',
            'code': 'Validation.Failed',
            'errors': {
              'quantity': ['Must be at least 1.'],
            },
            'payload': null,
          }),
        );

        expect(error.kind, ApiFailureKind.response);
        expect(error.status, 422);
        expect(error.code, 'Validation.Failed');
        expect(error.message, 'Validation failed.');
        expect(error.fieldErrors, {
          'quantity': ['Must be at least 1.'],
        });
      },
    );

    test('a 404 keeps its code', () async {
      final error = await _failure(
        jsonBody(404, {
          'status': false,
          'message': 'Not found.',
          'code': 'Shop.ItemNotFound',
          'errors': null,
        }),
      );

      expect(error.status, 404);
      expect(error.code, 'Shop.ItemNotFound');
      expect(error.isNotBuilt, isFalse);
    });

    test('a 501 Stub.Disabled is a route not built yet', () async {
      final error = await _failure(
        jsonBody(501, {
          'status': false,
          'message': 'This endpoint is not built yet.',
          'code': ApiException.stubDisabledCode,
        }),
      );

      expect(error.isNotBuilt, isTrue);
    });

    test('a 200 whose envelope says status false is a failure', () async {
      final error = await _failure(
        jsonBody(200, {
          'status': false,
          'message': 'Refused.',
          'code': 'Something.Refused',
        }),
      );

      expect(error.kind, ApiFailureKind.response);
      expect(error.status, 200);
      expect(error.code, 'Something.Refused');
    });

    test('a problem details body gives its title as the message', () async {
      final error = await _failure(
        jsonBody(500, {
          'title': 'An unexpected error occurred.',
          'status': 500,
        }),
      );

      expect(error.status, 500);
      expect(error.code, isNull);
      expect(error.message, 'An unexpected error occurred.');
    });

    test('an answer without a body keeps its status', () async {
      for (final status in [401, 403, 429]) {
        final error = await _failure(emptyBody(status));

        expect(error.kind, ApiFailureKind.response);
        expect(error.status, status);
        expect(error.code, isNull);
      }
    });

    test('no answer at all is a network failure', () async {
      final dio = _dio(
        FakeHttpAdapter(
          (request) => throw DioException.connectionError(
            requestOptions: request,
            reason: 'offline',
          ),
        ),
      );

      final error = await guard(() => dio.get<Object?>('/api/v1/x'))
          .then<ApiException?>(
            (_) => null,
            onError: (Object e) => e as ApiException,
          );

      expect(error?.kind, ApiFailureKind.network);
      expect(error?.status, isNull);
    });

    test(
      'a token that cannot be read is a client failure, not a network one',
      () async {
        final adapter = FakeHttpAdapter((_) => jsonBody(200, ok(null)));
        final dio = createApiDio(
          baseUrl: 'http://api.test',
          tokens: _BrokenTokens(),
          language: () => 'en',
          adapter: adapter,
        );

        await expectLater(
          guard(() => dio.get<Object?>('/api/v1/x')),
          throwsA(
            isA<ApiException>().having(
              (e) => e.kind,
              'kind',
              ApiFailureKind.client,
            ),
          ),
        );
        expect(adapter.requests, isEmpty);
      },
    );

    test('an answer the app cannot read is unreadable', () async {
      await expectLater(
        guard<int>(() async => throw const FormatException('bad')),
        throwsA(
          isA<ApiException>().having(
            (e) => e.kind,
            'kind',
            ApiFailureKind.unreadable,
          ),
        ),
      );
      expect(
        () => requirePayload<int>(null),
        throwsA(
          isA<ApiException>().having(
            (e) => e.kind,
            'kind',
            ApiFailureKind.unreadable,
          ),
        ),
      );
    });
  });

  test('paging helpers say whether more follows', () {
    const last = OffsetPage<int>(
      items: [1],
      page: 2,
      pageSize: 1,
      totalCount: 2,
      totalPages: 2,
    );
    const first = OffsetPage<int>(
      items: [1],
      page: 1,
      pageSize: 1,
      totalCount: 2,
      totalPages: 2,
    );
    expect(first.hasNextPage, isTrue);
    expect(last.hasNextPage, isFalse);
    expect(const CursorPage<int>(items: []).hasMore, isFalse);
    expect(const CursorPage<int>(items: [], nextCursor: 'c').hasMore, isTrue);
  });

  test('each idempotency key is a new UUID v4', () {
    final keys = {for (var i = 0; i < 100; i++) newIdempotencyKey()};
    expect(keys, hasLength(100));
    expect(
      keys.every(
        RegExp(
          r'^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$',
        ).hasMatch,
      ),
      isTrue,
    );
  });
}
