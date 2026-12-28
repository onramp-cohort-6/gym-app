import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';
import 'package:gymhive/infrastructure/api/realtime_api.dart';

import 'support/fake_http.dart';
import 'support/session_support.dart';

/// The API calls with a real [SessionTokens]: the token is renewed before and after the API refuses it.
void main() {
  late DateTime now;
  late MemoryRefreshStore store;
  late SessionTokens tokens;
  late FakeHttpAdapter adapter;
  late Dio dio;
  late int refreshCalls;
  late Future<NativeSession> Function() onRefresh;
  late String accepted;
  late Future<NativeSession> Function() onSwitch;

  setUp(() {
    now = DateTime.now().toUtc();
    store = MemoryRefreshStore();
    refreshCalls = 0;
    accepted = fakeJwt(now.add(const Duration(minutes: 15)), 'new');
    onRefresh = () async => sessionOf(accepted, 'refresh-1');
    tokens = SessionTokens(
      store: store,
      refresh: (_) {
        refreshCalls++;
        return onRefresh();
      },
      switchWorkspace: (_, _) => onSwitch(),
    );
    onSwitch = () async => throw StateError('not used');
    addTearDown(tokens.dispose);
    // The API takes only the token it expects; any other bearer token is a 401.
    adapter = FakeHttpAdapter(
      (request) => request.headers['Authorization'] == 'Bearer $accepted'
          ? jsonBody(200, ok({'path': request.path}))
          : emptyBody(401),
    );
    dio = createApiDio(
      baseUrl: 'http://api.test',
      tokens: tokens,
      language: () => 'en',
      adapter: adapter,
    );
  });

  test('a token about to end is renewed before the request goes out', () async {
    await tokens.start(
      sessionOf(fakeJwt(now.add(const Duration(seconds: 20))), 'refresh-0'),
    );

    final response = await dio.get<Object?>('/api/v1/x');

    expect(response.statusCode, 200);
    expect(refreshCalls, 1);
    expect(adapter.requests, hasLength(1));
  });

  test('a 401 for a token the clock still trusts renews once and sends the request again', () async {
    await tokens.start(
      sessionOf(
        fakeJwt(now.add(const Duration(minutes: 10)), 'revoked'),
        'refresh-0',
      ),
    );

    final response = await dio.get<Object?>('/api/v1/x');

    expect(response.statusCode, 200);
    expect(refreshCalls, 1);
    expect(adapter.requests, hasLength(2));
  });

  test(
    'a wrong verification code is sent once: a resend would use a second guess',
    () async {
      final wrong = FakeHttpAdapter(
        (request) => jsonBody(401, {
          'status': false,
          'code': 'Auth.InvalidVerificationCode',
        }),
      );
      await tokens.start(sessionOf(accepted, 'refresh-0'));
      final api = createApiDio(
        baseUrl: 'http://api.test',
        tokens: tokens,
        language: () => 'en',
        adapter: wrong,
      );

      await expectLater(
        api.post<Object?>('/api/v1/x'),
        throwsA(isA<DioException>()),
      );

      expect(wrong.requests, hasLength(1));
      expect(refreshCalls, 0);
    },
  );

  test('a request that is refused again after the renewal fails and is not sent a third time', () async {
    accepted = 'a-token-nobody-has';
    onRefresh = () async => sessionOf('another-token', 'refresh-1');
    await tokens.start(
      sessionOf(
        fakeJwt(now.add(const Duration(minutes: 10)), 'revoked'),
        'refresh-0',
      ),
    );

    await expectLater(
      dio.get<Object?>('/api/v1/x'),
      throwsA(
        isA<DioException>().having(
          (e) => e.response?.statusCode,
          'status',
          401,
        ),
      ),
    );

    expect(adapter.requests, hasLength(2));
    expect(tokens.hasSession, isTrue, reason: 'one 401 never ends the session');
  });

  test(
    'a refresh the API refuses ends the session and the request fails',
    () async {
      await tokens.start(
        sessionOf(
          fakeJwt(now.add(const Duration(minutes: 10)), 'revoked'),
          'refresh-0',
        ),
      );
      onRefresh = () async => throw unauthorized;
      var expired = 0;
      final sub = tokens.expired.listen((_) => expired++);
      addTearDown(sub.cancel);

      await expectLater(
        dio.get<Object?>('/api/v1/x'),
        throwsA(isA<DioException>()),
      );
      await Future<void>.delayed(Duration.zero);

      expect(expired, 1);
      expect(store.value, isNull);
    },
  );

  test('no network while renewing fails the request as offline and keeps the session', () async {
    await tokens.start(
      sessionOf(
        fakeJwt(now.add(const Duration(minutes: 10)), 'revoked'),
        'refresh-0',
      ),
    );
    onRefresh = () async => throw offline;
    var expired = 0;
    final sub = tokens.expired.listen((_) => expired++);
    addTearDown(sub.cancel);

    await expectLater(
      dio.get<Object?>('/api/v1/x'),
      throwsA(
        isA<DioException>().having(
          (e) => e.error,
          'error',
          isA<ApiException>(),
        ),
      ),
    );
    await Future<void>.delayed(Duration.zero);

    expect(expired, 0);
    expect(tokens.hasSession, isTrue);
    expect(store.value, 'refresh-0');
  });

  test('the live connection asks for the token every time, so it gets the renewed one', () async {
    await tokens.start(
      sessionOf(
        fakeJwt(now.add(const Duration(seconds: 20)), 'old'),
        'refresh-0',
      ),
    );
    final factory = hubAccessToken(tokens);

    final first = await factory();
    final second = await factory();

    expect(first, accepted);
    expect(second, accepted);
    expect(refreshCalls, 1);
  });

  test('a 401 whose renewal lands in another gym is not sent there', () async {
    final old = fakeJwt(
      now.add(const Duration(minutes: 10)),
      'revoked',
      'gym-a',
    );
    await tokens.start(sessionOf(old, 'refresh-0'));
    accepted = fakeJwt(now.add(const Duration(minutes: 15)), 'new', 'gym-b');
    onRefresh = () async => sessionOf(accepted, 'refresh-1');
    final lost = <String?>[];
    final sub = tokens.gymLost.listen(lost.add);

    await expectLater(
      dio.get<Object?>('/api/v1/x'),
      throwsA(isA<DioException>()),
    );
    await Future<void>.delayed(Duration.zero);
    await sub.cancel();

    // One request went out (gym A, refused); nothing went out in gym B.
    expect(adapter.requests, hasLength(1));
    expect(refreshCalls, 1);
    expect(lost, ['gym-b']);
  });

  test('two requests in flight in the old gym: neither is sent again in the new one', () async {
    final old = fakeJwt(
      now.add(const Duration(minutes: 10)),
      'revoked',
      'gym-a',
    );
    await tokens.start(sessionOf(old, 'refresh-0'));
    accepted = fakeJwt(now.add(const Duration(minutes: 15)), 'new', 'gym-b');
    onRefresh = () async => sessionOf(accepted, 'refresh-1');

    final first = dio.get<Object?>('/api/v1/a');
    final second = dio.get<Object?>('/api/v1/b');
    final results = await Future.wait([
      first.then<Object?>((r) => r, onError: (Object e) => e),
      second.then<Object?>((r) => r, onError: (Object e) => e),
    ]);
    await Future<void>.delayed(Duration.zero);

    expect(results, everyElement(isA<DioException>()));
    // Each went out once, in gym A, and was refused; nothing went out in gym B.
    expect(adapter.requests, hasLength(2));
    expect(
      adapter.requests.map((r) => r.headers['Authorization']),
      everyElement('Bearer $old'),
    );
    expect(refreshCalls, 1);
  });

  test('a request waiting while a gym switch finishes is never sent', () async {
    await tokens.start(
      sessionOf(
        fakeJwt(now.add(const Duration(seconds: 20)), 'old', 'gym-a'),
        'refresh-0',
      ),
    );
    final gate = Completer<NativeSession>();
    onSwitch = () => gate.future;
    accepted = fakeJwt(now.add(const Duration(minutes: 15)), 'new', 'gym-b');
    final switched = tokens.switchTo('gym-b');
    await Future<void>.delayed(Duration.zero);

    final waiting = expectLater(
      dio.get<Object?>('/api/v1/a'),
      throwsA(isA<DioException>()),
    );
    // Let the request reach the token step before the switch finishes.
    await pumpEventQueue();
    gate.complete(sessionOf(accepted, 'refresh-2'));
    await switched;
    await waiting;

    expect(adapter.requests, isEmpty);
  });
}
