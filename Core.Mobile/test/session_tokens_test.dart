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

    test('the new refresh token is stored', () async {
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

  group('a phone clock that is wrong', () {
    String skewed(String tag) => fakeJwt(
      // The server clock: issued 1 h ago by the phone's reckoning, valid 15 min.
      now.add(const Duration(hours: 1, minutes: 15)),
      tag,
      null,
      now.add(const Duration(hours: 1)),
    );

    test(
      'a clock an hour behind the server does not refresh on every request',
      () async {
        onRefresh = (_) async =>
            sessionOf(skewed('s${renewals++}'), 'refresh-1');
        await tokens.start(sessionOf(skewed('first'), 'refresh-0'));

        for (var i = 0; i < 12; i++) {
          await tokens.accessToken();
        }

        expect(refreshCalls, isEmpty);
      },
    );

    test(
      'the token is still renewed when its own lifetime is nearly over',
      () async {
        await tokens.start(sessionOf(skewed('first'), 'refresh-0'));

        now = now.add(const Duration(minutes: 14, seconds: 30));
        await tokens.accessToken();

        expect(refreshCalls, ['refresh-0']);
      },
    );
  });

  group('secure storage that fails', () {
    test('a failed save keeps the new refresh token in memory, so the old one is never sent again', () async {
      await startSession(lives: const Duration(seconds: 30));
      store.failWrites = true;

      await tokens.accessToken();
      now = now.add(const Duration(minutes: 20));
      await tokens.accessToken();

      expect(refreshCalls, ['refresh-0', 'refresh-1']);
      expect(tokens.refreshTokenForLogout, 'refresh-2');
    });

    test('when the new token cannot be saved, the old one is removed, so a restart asks for a sign-in', () async {
      await startSession(lives: const Duration(seconds: 30));
      store.failWrites = true;

      await tokens.accessToken();

      // The stored token is the one the server just replaced: it must not be left to be sent after a restart.
      expect(store.value, isNull);
      final restarted = SessionTokens(
        store: store,
        refresh: (_) async => throw StateError('must not be called'),
        switchWorkspace: (_, _) async => throw StateError('not used'),
      );
      addTearDown(restarted.dispose);
      expect(await restarted.restore(), isFalse);
      expect(restarted.hasSession, isFalse);
    });

    test('a failed clear still ends the session and fires expired', () async {
      await startSession(lives: const Duration(seconds: 30));
      onRefresh = (_) async => throw unauthorized;
      store.failClears = true;

      final fired = await countExpired(() async {
        // The refused refresh is the session's end: nothing is sent with the old token.
        expect(await tokens.accessToken(), isNull);
      });

      expect(fired, 1);
      expect(tokens.hasSession, isFalse);
    });

    test('a failed clear on sign-out still ends the session', () async {
      await startSession();
      store.failClears = true;

      await tokens.clear();

      expect(tokens.hasSession, isFalse);
      expect(await tokens.accessToken(), isNull);
    });
  });

  group('losing the gym', () {
    String inGym(String gym, String tag) =>
        fakeJwt(now.add(const Duration(minutes: 15)), tag, gym);

    test('a refresh that lands in another gym keeps the tokens, signals once and sends nothing', () async {
      await tokens.start(
        sessionOf(
          fakeJwt(now.add(const Duration(seconds: 30)), 'old', 'gym-a'),
          'refresh-0',
        ),
      );
      onRefresh = (_) async => sessionOf(inGym('gym-b', 'new'), 'refresh-1');
      final lost = <String?>[];
      final sub = tokens.gymLost.listen(lost.add);

      await expectLater(
        tokens.accessToken(),
        throwsA(
          isA<ApiException>().having(
            (e) => e.code,
            'code',
            'Auth.WorkspaceAccessRevoked',
          ),
        ),
      );
      await Future<void>.delayed(Duration.zero);
      await sub.cancel();

      expect(lost, ['gym-b']);
      // The new refresh token is kept: the old one must never be sent again.
      expect(store.value, 'refresh-1');
      expect(tokens.hasSession, isTrue);
    });

    test('after a refused request, the renewal in another gym says not to send it again', () async {
      final old = inGym('gym-a', 'old');
      await tokens.start(sessionOf(old, 'refresh-0'));
      onRefresh = (_) async => sessionOf(inGym('gym-b', 'new'), 'refresh-1');

      expect(await tokens.refreshAfterRejection(old), isFalse);
    });

    test('a request made in the old gym is not sent again after the session moved on, even if another request renewed it', () async {
      final old = inGym('gym-a', 'old');
      await tokens.start(sessionOf(old, 'refresh-0'));
      onRefresh = (_) async => sessionOf(inGym('gym-b', 'new'), 'refresh-1');
      // The first refused request triggers the renewal, which lands in gym B.
      expect(await tokens.refreshAfterRejection(old), isFalse);

      // A second request, made in gym A, is refused after the renewal finished: the token held now is another gym's.
      expect(await tokens.refreshAfterRejection(old), isFalse);
      expect(refreshCalls, ['refresh-0']);
    });

    test('a request made in the gym the session is in still gets the renewed token', () async {
      final old = inGym('gym-a', 'old');
      await tokens.start(sessionOf(old, 'refresh-0'));
      onRefresh = (_) async => sessionOf(inGym('gym-a', 'new'), 'refresh-1');
      expect(await tokens.refreshAfterRejection(old), isTrue);

      // Another request that was refused with the same old token: already renewed, no second refresh.
      expect(await tokens.refreshAfterRejection(old), isTrue);
      expect(refreshCalls, ['refresh-0']);
    });

    test('a refresh in the same gym, and a switch to another gym, are not a loss', () async {
      await tokens.start(
        sessionOf(
          fakeJwt(now.add(const Duration(seconds: 30)), 'old', 'gym-a'),
          'refresh-0',
        ),
      );
      onRefresh = (_) async => sessionOf(inGym('gym-a', 'new'), 'refresh-1');
      onSwitch = (_, _) async => sessionOf(inGym('gym-b', 'sw'), 'switched-0');
      var lost = 0;
      final sub = tokens.gymLost.listen((_) => lost++);

      expect(await tokens.accessToken(), isNotNull);
      await tokens.switchTo('gym-b');
      // After the switch the member is in gym B, and so is their next renewal.
      onRefresh = (_) async => sessionOf(inGym('gym-b', 'n2'), 'refresh-2');
      now = now.add(const Duration(minutes: 20));
      expect(await tokens.accessToken(), isNotNull);
      await Future<void>.delayed(Duration.zero);
      await sub.cancel();

      expect(lost, 0);
    });
  });

  group('a gym switch while a request waits for its token', () {
    String inGym(String gym, String tag, [Duration? lives]) =>
        fakeJwt(now.add(lives ?? const Duration(minutes: 15)), tag, gym);

    final cancelled = throwsA(
      isA<ApiException>().having((e) => e.kind, 'kind', ApiFailureKind.client),
    );

    /// A session in gym A whose token needs a renewal, with a switch to [to] held at the API.
    Future<(Completer<NativeSession>, Future<void>)> switchInFlight({
      String to = 'gym-b',
    }) async {
      await tokens.start(
        sessionOf(
          inGym('gym-a', 'old', const Duration(seconds: 30)),
          'refresh-0',
        ),
      );
      final gate = Completer<NativeSession>();
      onSwitch = (_, _) => gate.future;
      onRefresh = (_) async => sessionOf(inGym(to, 'renewed'), 'refresh-2');
      final switched = tokens.switchTo(to);
      await Future<void>.delayed(Duration.zero);
      return (gate, switched);
    }

    test('it is cancelled, not given the new gym token', () async {
      final (gate, switched) = await switchInFlight();

      final waiting = expectLater(tokens.accessToken(), cancelled);
      gate.complete(sessionOf(inGym('gym-b', 'sw'), 'refresh-1'));

      await switched;
      await waiting;
    });

    test(
      'it is cancelled when the app was opened offline and had no token yet',
      () async {
        store.value = 'stored';
        onRefresh = (_) async => throw offline;
        await expectLater(tokens.restore(), throwsA(isA<ApiException>()));
        onRefresh = (_) async => sessionOf(inGym('gym-b', 'r'), 'refresh-2');
        final gate = Completer<NativeSession>();
        onSwitch = (_, _) => gate.future;
        final switched = tokens.switchTo('gym-b');
        await pumpEventQueue();

        final waiting = expectLater(tokens.accessToken(), cancelled);
        gate.complete(sessionOf(inGym('gym-b', 'sw'), 'refresh-1'));

        await switched;
        await waiting;
      },
    );

    test('a request made after the switch gets the new gym token', () async {
      final (gate, switched) = await switchInFlight();
      gate.complete(sessionOf(inGym('gym-b', 'sw'), 'refresh-1'));
      await switched;

      final token = await tokens.accessToken();

      expect(accessTokenWorkspace(token!), 'gym-b');
    });

    test('a switch to the same gym does not cancel it', () async {
      final (gate, switched) = await switchInFlight(to: 'gym-a');

      final waiting = tokens.accessToken();
      gate.complete(sessionOf(inGym('gym-a', 'sw'), 'refresh-1'));
      await switched;

      expect(accessTokenWorkspace((await waiting)!), 'gym-a');
    });

    test('a switch that fails does not cancel it', () async {
      final (gate, switched) = await switchInFlight();
      onRefresh = (_) async => sessionOf(inGym('gym-a', 'n'), 'refresh-1');

      final waiting = tokens.accessToken();
      final failed = expectLater(switched, throwsA(isA<ApiException>()));
      gate.completeError(offline);
      await failed;

      expect(accessTokenWorkspace((await waiting)!), 'gym-a');
    });
  });
}
