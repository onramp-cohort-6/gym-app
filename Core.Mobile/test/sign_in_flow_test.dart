import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_models.dart';
import 'package:gymhive/features/auth/auth_providers.dart';
import 'package:gymhive/features/auth/auth_repository.dart';
import 'package:gymhive/features/auth/gym_choice.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

import 'support/fake_auth_repository.dart';
import 'support/fake_http.dart';
import 'support/session_support.dart';

WorkspaceMembershipResponse ws(
  String id,
  String name, {
  int kind = 1,
  bool current = false,
  bool active = true,
}) => WorkspaceMembershipResponse.fromJson({
  // Built from JSON, not the constructor: #539 adds a required membershipStatus to the model, and an unknown
  // key is ignored before it, so this compiles and reads the same on both sides.
  'workspaceId': id,
  'workspaceName': name,
  'roleId': 'r',
  'roleName': 'Member',
  'roleLevel': 10,
  'isCurrent': current,
  'isWorkspaceActive': active,
  'kind': kind,
  'membershipStatus': 'Active',
});

List<MyGymEntry> entries(
  List<WorkspaceMembershipResponse> list, {
  Set<String> pending = const {},
}) => [
  for (final w in list)
    MyGymEntry(gym: w, pending: pending.contains(w.workspaceId)),
];

class _Gyms implements GymsApi {
  _Gyms(this.list);
  List<WorkspaceMembershipResponse> list;
  Object? error;

  /// Gym ids whose membership is pending.
  Set<String> pending = {};

  @override
  Future<List<MyGymEntry>> myGymEntries() async {
    if (error != null) throw error!;
    return [
      for (final w in list)
        MyGymEntry(gym: w, pending: pending.contains(w.workspaceId)),
    ];
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => throw UnimplementedError();
}

/// Sign-in, restore and sign-out over a fake network, and the gym a session lands in (#500).
void main() {
  group('the gym a session lands in', () {
    test('a session on a gym keeps that gym, whatever its name', () {
      final choice = chooseGym(
        entries([
          ws('a', 'Alpha'),
          ws('z', 'Zeta', current: true),
          ws('p', 'Me', kind: 0),
        ]),
      );
      expect(choice.gymId, 'z');
      expect(choice.switchTo, isFalse);
    });

    test('the Personal workspace goes to the first active gym by name', () {
      final choice = chooseGym(
        entries([
          ws('p', 'Me', kind: 0, current: true),
          ws('b', 'beta'),
          ws('a', 'Alpha'),
          ws('s', 'Aardvark', active: false),
        ]),
      );
      expect(choice.gymId, 'a');
      expect(choice.switchTo, isTrue);
    });

    test('a suspended current gym is not kept', () {
      final choice = chooseGym(
        entries([
          ws('s', 'Suspended', current: true, active: false),
          ws('b', 'Beta'),
        ]),
      );
      expect(choice.gymId, 'b');
      expect(choice.switchTo, isTrue);
    });

    test('a pending gym is never chosen, even as the session gym', () {
      final choice = chooseGym(
        entries(
          [ws('a', 'Alpha', current: true), ws('b', 'Beta')],
          pending: {'a'},
        ),
      );
      expect(choice.gymId, 'b');
      expect(choice.switchTo, isTrue);
    });

    test('a member whose only gym is pending goes to the join screen', () {
      final choice = chooseGym(
        entries([ws('a', 'Alpha', current: true)], pending: {'a'}),
      );
      expect(choice.gymId, isNull);
    });

    test('no active gym means the join screen', () {
      expect(
        chooseGym(entries([ws('p', 'Me', kind: 0, current: true)])).gymId,
        isNull,
      );
      expect(chooseGym(const []).gymId, isNull);
    });
  });

  group('RealAuthRepository', () {
    late FakeHttpAdapter adapter;
    late MemoryRefreshStore store;
    late _Gyms gyms;
    late AuthRepository repository;

    Map<String, Object?> tokens(String tag, {bool mustChange = false}) => ok({
      'accessToken': fakeJwt(DateTime.now().add(const Duration(hours: 1)), tag),
      'refreshToken': 'refresh-$tag',
      'mustChangeCredentials': mustChange,
      'mustChangePassword': false,
    });

    void build(ResponseBody Function(RequestOptions) respond) {
      adapter = FakeHttpAdapter(respond);
      store = MemoryRefreshStore();
      gyms = _Gyms([ws('g', 'Gym', current: true)]);
      final api = AuthApi(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => 'en',
          adapter: adapter,
          headers: const {'X-Client': 'native'},
        ),
      );
      final sessionTokens = SessionTokens(
        store: store,
        refresh: api.refresh,
        switchWorkspace: api.switchWorkspace,
      );
      repository = RealAuthRepository(SessionApi(api, sessionTokens), gyms);
    }

    Future<Object?> failureOf(Future<Object?> call) async {
      try {
        await call;
      } on AuthException catch (e) {
        return e.failure;
      }
      return null;
    }

    const request = SignInRequest(identifier: 'alex', password: 'pw-123456');

    test('sign-in stores the refresh token and lands in the gym', () async {
      build((_) => jsonBody(200, tokens('1')));
      final result = await repository.signIn(request);
      expect(result.gymId, 'g');
      expect(result.membershipStatus, MembershipStatus.active);
      expect(store.value, 'refresh-1');
      expect(adapter.requests.single.path, '/api/v1/Auth/login');
    });

    test(
      'from the Personal workspace it switches and keeps the new token',
      () async {
        build(
          (r) => jsonBody(
            200,
            r.path.endsWith('switch-workspace') ? tokens('2') : tokens('1'),
          ),
        );
        gyms.list = [ws('p', 'Me', kind: 0, current: true), ws('g', 'Gym')];
        final result = await repository.signIn(request);
        expect(result.gymId, 'g');
        expect(adapter.requests.last.data, containsPair('workspaceId', 'g'));
        expect(store.value, 'refresh-2');
      },
    );

    test('with no active gym the member goes to the join screen', () async {
      build((_) => jsonBody(200, tokens('1')));
      gyms.list = [ws('p', 'Me', kind: 0, current: true)];
      final result = await repository.signIn(request);
      expect(result.membershipStatus, MembershipStatus.none);
      expect(result.gymId, isNull);
    });

    test('a pending gym is skipped: no switch into it, the join screen when it is the only one', () async {
      build((_) => jsonBody(200, tokens('1')));
      gyms.list = [ws('p', 'Me', kind: 0, current: true), ws('g', 'Gym')];
      gyms.pending = {'g'};
      final result = await repository.signIn(request);
      expect(result.membershipStatus, MembershipStatus.none);
      expect(result.gymId, isNull);
      expect(
        adapter.requests.where((r) => r.path.endsWith('switch-workspace')),
        isEmpty,
      );
    });

    test('a wrong password is invalidCredentials and stores nothing', () async {
      build(
        (_) =>
            jsonBody(401, {'status': false, 'code': 'Auth.InvalidCredentials'}),
      );
      expect(
        await failureOf(repository.signIn(request)),
        AuthFailure.invalidCredentials,
      );
      expect(store.value, isNull);
    });

    test('no network is the network failure', () async {
      build(
        (_) => throw DioException.connectionError(
          requestOptions: RequestOptions(),
          reason: 'offline',
        ),
      );
      expect(await failureOf(repository.signIn(request)), AuthFailure.network);
    });

    test('a two-factor account gets its message and no session', () async {
      build(
        (_) => jsonBody(
          200,
          ok({'mfaChallengeToken': 'x', 'availableChannels': []}),
        ),
      );
      expect(
        await failureOf(repository.signIn(request)),
        AuthFailure.twoFactorRequired,
      );
      expect(store.value, isNull);
    });

    test(
      'an account that must change its password is signed out again',
      () async {
        build((_) => jsonBody(200, tokens('1', mustChange: true)));
        expect(
          await failureOf(repository.signIn(request)),
          AuthFailure.passwordChangeRequired,
        );
        expect(store.value, isNull);
        expect(adapter.requests.last.path, '/api/v1/Auth/logout');
      },
    );

    test(
      'a failed gym lookup signs out and does not keep the session',
      () async {
        build(
          (r) =>
              jsonBody(200, r.path.endsWith('login') ? tokens('1') : ok(null)),
        );
        gyms.error = const ApiException(kind: ApiFailureKind.network);
        expect(
          await failureOf(repository.signIn(request)),
          AuthFailure.network,
        );
        expect(store.value, isNull);
      },
    );

    test('restore opens the stored session, and is null without one', () async {
      build((_) => jsonBody(200, tokens('2')));
      expect(await repository.restore(), isNull);
      store.value = 'refresh-1';
      final result = await repository.restore();
      expect(result?.gymId, 'g');
      expect(store.value, 'refresh-2');
    });

    test('restore with a refused token is null and clears it', () async {
      build((_) => emptyBody(401));
      store.value = 'refresh-1';
      expect(await repository.restore(), isNull);
      expect(store.value, isNull);
    });

    test('restore without network throws and keeps the stored token', () async {
      build(
        (_) => throw DioException.connectionError(
          requestOptions: RequestOptions(),
          reason: 'offline',
        ),
      );
      store.value = 'refresh-1';
      expect(await failureOf(repository.restore()), AuthFailure.network);
      expect(store.value, 'refresh-1');
    });

    test('restore keeps trying after a gateway or rate limit answer, not after a server error', () async {
      for (final (status, failure) in [
        (429, AuthFailure.network),
        (503, AuthFailure.network),
        (500, AuthFailure.failed),
      ]) {
        build((_) => emptyBody(status));
        store.value = 'refresh-1';
        expect(
          await failureOf(repository.restore()),
          failure,
          reason: '$status',
        );
        expect(store.value, 'refresh-1', reason: '$status');
      }
    });

    test(
      'sign-out tells the server, then drops the token, even offline',
      () async {
        build((_) => jsonBody(200, tokens('1')));
        await repository.signIn(request);
        await repository.signOut();
        expect(adapter.requests.last.path, '/api/v1/Auth/logout');
        expect(
          adapter.requests.last.data,
          containsPair('refreshToken', 'refresh-1'),
        );
        expect(store.value, isNull);

        build(
          (r) => r.path.endsWith('login')
              ? jsonBody(200, tokens('1'))
              : throw DioException.connectionError(
                  requestOptions: r,
                  reason: 'offline',
                ),
        );
        await repository.signIn(request);
        await repository.signOut();
        expect(store.value, isNull);
      },
    );
  });

  group('the session follows the stored one', () {
    ProviderContainer make(AuthRepository repository) {
      final container = ProviderContainer(
        overrides: [authRepositoryProvider.overrideWithValue(repository)],
      );
      addTearDown(container.dispose);
      container.read(sessionProvider.notifier).set(SessionState.opening);
      container.read(activeGymIdProvider.notifier).set(null);
      return container;
    }

    test('a found session signs in with its gym', () async {
      final container = make(
        _Stored(
          const AuthResult(
            membershipStatus: MembershipStatus.active,
            gymId: 'g9',
          ),
        ),
      );
      container.listen(sessionLifecycleProvider, (_, _) {});
      await Future<void>.delayed(Duration.zero);
      expect(container.read(sessionProvider).signedIn, isTrue);
      expect(container.read(sessionProvider).starting, isFalse);
      expect(container.read(activeGymIdProvider), 'g9');
    });

    test('no stored session leaves the member signed out', () async {
      final container = make(_Stored(null));
      container.listen(sessionLifecycleProvider, (_, _) {});
      await Future<void>.delayed(Duration.zero);
      expect(container.read(sessionProvider).signedIn, isFalse);
      expect(container.read(sessionProvider).starting, isFalse);
    });

    test('offline at start keeps the member signed in', () async {
      final container = make(_Stored.offline());
      container.listen(sessionLifecycleProvider, (_, _) {});
      await Future<void>.delayed(Duration.zero);
      expect(container.read(sessionProvider).signedIn, isTrue);
      expect(container.read(sessionProvider).starting, isFalse);
    });

    test('a server error at start shows Welcome instead of retrying', () async {
      final container = make(_Stored.failing());
      container.listen(sessionLifecycleProvider, (_, _) {});
      await Future<void>.delayed(Duration.zero);
      expect(container.read(sessionProvider).signedIn, isFalse);
      expect(container.read(sessionProvider).starting, isFalse);
    });

    test('losing the gym drops its data and picks a gym again', () async {
      final stored =
          _Stored(
              const AuthResult(
                membershipStatus: MembershipStatus.active,
                gymId: 'a',
              ),
            )
            ..reopened = const AuthResult(
              membershipStatus: MembershipStatus.active,
              gymId: 'b',
            );
      final container = make(stored);
      container.listen(sessionLifecycleProvider, (_, _) {});
      await Future<void>.delayed(Duration.zero);
      expect(container.read(activeGymIdProvider), 'a');

      stored.loseGym();
      // The old gym's data goes at once (every gym provider watches the active gym).
      await Future<void>.delayed(Duration.zero);
      expect(container.read(activeGymIdProvider), isNot('a'));
      await Future<void>.delayed(Duration.zero);

      expect(container.read(activeGymIdProvider), 'b');
      expect(container.read(sessionProvider).signedIn, isTrue);
    });

    test('losing the only gym sends the member to the join screen', () async {
      final stored = _Stored(
        const AuthResult(membershipStatus: MembershipStatus.active, gymId: 'a'),
      );
      final container = make(stored);
      container.listen(sessionLifecycleProvider, (_, _) {});
      await Future<void>.delayed(Duration.zero);

      stored.loseGym();
      await Future<void>.delayed(Duration.zero);
      await Future<void>.delayed(Duration.zero);

      expect(container.read(activeGymIdProvider), isNull);
      expect(
        container.read(sessionProvider).membershipStatus,
        MembershipStatus.none,
      );
    });

    test('a refused session signs the member out', () async {
      final stored = _Stored(
        const AuthResult(membershipStatus: MembershipStatus.active, gymId: 'g'),
      );
      final container = make(stored);
      container.listen(sessionLifecycleProvider, (_, _) {});
      await Future<void>.delayed(Duration.zero);
      stored.expire();
      await Future<void>.delayed(Duration.zero);
      expect(container.read(sessionProvider).signedIn, isFalse);
      expect(container.read(activeGymIdProvider), isNull);
    });
  });
}

class _Stored extends FakeAuthRepository {
  _Stored(this.result) : _error = null, super(latency: Duration.zero);
  _Stored.offline()
    : result = null,
      _error = AuthFailure.network,
      super(latency: Duration.zero);
  _Stored.failing()
    : result = null,
      _error = AuthFailure.failed,
      super(latency: Duration.zero);

  final AuthResult? result;
  final AuthFailure? _error;
  final _expired = StreamController<void>.broadcast();

  void expire() => _expired.add(null);

  final _lost = StreamController<void>.broadcast();

  /// The gym the session is moved to when the member loses theirs.
  AuthResult reopened = const AuthResult(
    membershipStatus: MembershipStatus.none,
  );

  void loseGym() => _lost.add(null);

  @override
  Stream<void> get gymLost => _lost.stream;

  @override
  Future<AuthResult> reopenGym() async => reopened;

  @override
  Stream<void> get sessionExpired => _expired.stream;

  @override
  Future<AuthResult?> restore() async {
    if (_error != null) throw AuthException(_error);
    return result;
  }
}
