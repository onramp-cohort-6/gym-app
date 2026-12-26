import 'dart:async';

import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';

import 'support/session_support.dart';

void main() {
  late DateTime now;
  late MemoryRefreshStore store;
  late List<String> refreshCalls;
  late List<(String, String)> switchCalls;
  late Future<NativeSession> Function(String) onRefresh;
  late Future<NativeSession> Function(String, String) onSwitch;
  late SessionTokens tokens;
  late int renewals;

  String fresh() =>
      fakeJwt(now.add(const Duration(minutes: 15)), 'r${renewals++}');

  setUp(() {
    now = DateTime.utc(2026, 12, 28, 10);
    store = MemoryRefreshStore();
    refreshCalls = [];
    switchCalls = [];
    renewals = 0;
    onRefresh = (old) async =>
        sessionOf(fresh(), 'refresh-${refreshCalls.length}');
    onSwitch = (old, id) async =>
        sessionOf(fresh(), 'switched-${switchCalls.length}');
    tokens = SessionTokens(
      store: store,
      refresh: (old) {
        refreshCalls.add(old);
        return onRefresh(old);
      },
      switchWorkspace: (old, id) {
        switchCalls.add((old, id));
        return onSwitch(old, id);
      },
      now: () => now,
    );
    addTearDown(tokens.dispose);
  });

  Future<String> startSession({
    Duration lives = const Duration(minutes: 15),
  }) async {
    final access = fakeJwt(now.add(lives), 'first');
    await tokens.start(sessionOf(access, 'refresh-0'));
    return access;
  }

  /// What a refused refresh looks like to the app: [SessionTokens.expired] fires once.
  Future<int> countExpired(Future<void> Function() act) async {
    var fired = 0;
    final sub = tokens.expired.listen((_) => fired++);
    await act();
    await Future<void>.delayed(Duration.zero);
    await sub.cancel();
    return fired;
  }

  group('keeping the session', () {
    test('a started session keeps the refresh token in secure storage and serves the access token', () async {
      final access = await startSession();

      expect(store.value, 'refresh-0');
      expect(await tokens.accessToken(), access);
      expect(refreshCalls, isEmpty);
    });

    test(
      'with no session there is no token and nothing is asked of the API',
      () async {
        expect(await tokens.accessToken(), isNull);
        expect(refreshCalls, isEmpty);
      },
    );
  });

  group('renewing by itself', () {
    test(
      'a token that ends within a minute is renewed before it is sent',
      () async {
        await startSession(lives: const Duration(seconds: 30));

        final token = await tokens.accessToken();

        expect(refreshCalls, ['refresh-0']);
        expect(
          accessTokenExpiry(token!)!
              .isAfter(now.add(const Duration(minutes: 10))),
          isTrue,
        );
      },
    );

    test(
      'ten requests at once cause one refresh and all get the new token',
      () async {
        await startSession(lives: const Duration(seconds: 30));
        final gate = Completer<NativeSession>();
        onRefresh = (_) => gate.future;

        final all = [for (var i = 0; i < 10; i++) tokens.accessToken()];
        await Future<void>.delayed(Duration.zero);
        gate.complete(sessionOf(fresh(), 'refresh-1'));

        final results = await Future.wait(all);
        expect(refreshCalls, hasLength(1));
        expect(results.toSet(), hasLength(1));
        expect(results.first, isNot(startsWith('refresh')));
      },
    );

    test('the new refresh token is stored, and stored before the new access token is used', () async {
      await startSession(lives: const Duration(seconds: 30));
      await tokens.accessToken();

      expect(store.writes, ['refresh-0', 'refresh-1']);
      expect(store.value, 'refresh-1');
    });
  });

  group('a refused refresh, and no network', () {
    test('a refresh the API refuses ends the session once', () async {
      await startSession(lives: const Duration(seconds: 30));
      onRefresh = (_) async => throw unauthorized;

      final fired = await countExpired(() async {
        // Nothing is sent with the old token once the API refused the renewal.
        expect(await tokens.accessToken(), isNull);
      });

      expect(fired, 1);
      expect(store.value, isNull);
      expect(tokens.hasSession, isFalse);
      expect(await tokens.accessToken(), isNull);
    });

    test(
      'no network does not end the session and keeps the stored token',
      () async {
        await startSession(lives: const Duration(seconds: 30));
        onRefresh = (_) async => throw offline;

        final fired = await countExpired(() async {
          // The old token still lives for 30 seconds, so the request goes out with it.
          expect(await tokens.accessToken(), isNotNull);
        });

        expect(fired, 0);
        expect(store.value, 'refresh-0');
        expect(tokens.hasSession, isTrue);
      },
    );

    test('no network with a token that has ended fails the request as offline, then recovers', () async {
      await startSession(lives: const Duration(seconds: 30));
      now = now.add(const Duration(minutes: 1));
      onRefresh = (_) async => throw offline;

      await expectLater(
        tokens.accessToken(),
        throwsA(
          isA<ApiException>().having(
            (e) => e.kind,
            'kind',
            ApiFailureKind.network,
          ),
        ),
      );
      expect(tokens.hasSession, isTrue);

      onRefresh = (_) async => sessionOf(fresh(), 'refresh-1');
      expect(await tokens.accessToken(), isNotNull);
    });

    test(
      'a server error or a rate limit on refresh does not end the session',
      () async {
        await startSession(lives: const Duration(seconds: 30));
        for (final status in [429, 500, 503]) {
          onRefresh = (_) async =>
              throw ApiException(kind: ApiFailureKind.response, status: status);
          await tokens.accessToken();
          expect(tokens.hasSession, isTrue, reason: '$status');
        }
      },
    );
  });

  group('refresh and gym switch share one queue', () {
    test('a switch that starts during a refresh waits and uses the refresh token the refresh returned', () async {
      await startSession(lives: const Duration(seconds: 30));
      final gate = Completer<NativeSession>();
      onRefresh = (_) => gate.future;

      final renewal = tokens.accessToken();
      await Future<void>.delayed(Duration.zero);
      final switched = tokens.switchTo('gym-1');
      await Future<void>.delayed(Duration.zero);
      expect(switchCalls, isEmpty, reason: 'must wait for the refresh');

      gate.complete(sessionOf(fresh(), 'refresh-1'));
      await renewal;
      await switched;

      expect(switchCalls, [('refresh-1', 'gym-1')]);
      expect(store.value, 'switched-1');
    });

    test('a refresh that starts during a switch waits and uses the refresh token the switch returned', () async {
      final access = await startSession();
      final gate = Completer<NativeSession>();
      onSwitch = (_, _) => gate.future;

      final switched = tokens.switchTo('gym-1');
      await Future<void>.delayed(Duration.zero);
      final renewal = tokens.refreshAfterRejection(access);
      await Future<void>.delayed(Duration.zero);
      expect(refreshCalls, isEmpty, reason: 'must wait for the switch');

      gate.complete(sessionOf(fresh(), 'switched-new'));
      await switched;
      await renewal;

      expect(refreshCalls, ['switched-new']);
    });
  });

  group('restoring after a restart', () {
    test('with nothing stored there is no session', () async {
      expect(await tokens.restore(), isFalse);
      expect(refreshCalls, isEmpty);
    });

    test(
      'a stored token is renewed and the member is signed in again',
      () async {
        store.value = 'stored';

        expect(await tokens.restore(), isTrue);
        expect(refreshCalls, ['stored']);
        expect(await tokens.accessToken(), isNotNull);
      },
    );

    test(
      'no network at start keeps the stored token for the next try',
      () async {
        store.value = 'stored';
        onRefresh = (_) async => throw offline;

        await expectLater(tokens.restore(), throwsA(isA<ApiException>()));
        expect(store.value, 'stored');
        expect(tokens.hasSession, isTrue);
      },
    );
  });
}
