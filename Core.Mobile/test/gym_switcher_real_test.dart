import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_repository.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';
import 'support/session_support.dart';

Map<String, Object?> _gym(
  String id,
  String name, {
  bool current = false,
  int kind = 1,
  bool active = true,
  String? status,
}) => {
  'workspaceId': id,
  'workspaceName': name,
  'roleId': 'r',
  'roleName': 'Member',
  'roleLevel': 3,
  'isCurrent': current,
  'isWorkspaceActive': active,
  'kind': kind,
  'displayName': null,
  'logoUrl': null,
  'timeZone': null,
  'currency': null,
  'membershipStatus': ?status,
};

/// `RealGymSwitcherRepository` over a fake network.
void main() {
  late FakeHttpAdapter adapter;
  late GymSwitcherRepository repository;

  Future<void> build(
    List<Map<String, Object?>> gyms, {
    bool switchRefused = false,
  }) async {
    adapter = FakeHttpAdapter((r) {
      if (r.path == '/api/v1/Auth/my-workspaces') {
        return jsonBody(200, ok(gyms));
      }
      if (switchRefused && r.path.endsWith('/switch-workspace')) {
        return jsonBody(403, {
          'status': false,
          'code': 'Auth.WorkspaceDeactivated',
        });
      }
      return jsonBody(
        200,
        ok({
          'accessToken': fakeJwt(
            DateTime.now().add(const Duration(hours: 1)),
            'new',
          ),
          'refreshToken': 'refresh-new',
        }),
      );
    });
    final authApi = AuthApi(
      createApiDio(
        baseUrl: 'http://api.test',
        tokens: InMemoryTokenProvider(),
        language: () => 'en',
        adapter: adapter,
        headers: const {'X-Client': 'native'},
      ),
    );
    final tokens = SessionTokens(
      store: MemoryRefreshStore('refresh-old'),
      refresh: authApi.refresh,
      switchWorkspace: authApi.switchWorkspace,
    );
    await tokens.start(
      sessionOf(
        fakeJwt(DateTime.now().add(const Duration(hours: 1)), 'old'),
        'refresh-old',
      ),
    );
    repository = RealGymSwitcherRepository(
      apiContainer(adapter).read(gymsApiProvider),
      SessionApi(authApi, tokens),
    );
  }

  List<String> paths() => [for (final r in adapter.requests) r.path];

  test('lists the gyms and never the Personal workspace', () async {
    await build([
      _gym('g1', 'Alpha', current: true),
      _gym('p', 'Personal', kind: 0),
      _gym('g2', 'Beta', active: false),
    ]);
    final gyms = await repository.myGyms();
    expect([for (final g in gyms) g.workspaceId], ['g1', 'g2']);
    expect(gyms.first.isCurrent, isTrue);
    expect(gyms.last.isWorkspaceActive, isFalse);
  });

  test('a waiting gym is pending, one without a status is not', () async {
    await build([
      _gym('g1', 'Alpha', current: true, status: 'Active'),
      _gym('g2', 'Beta', status: 'Pending'),
      _gym('g3', 'Gamma'),
    ]);
    final gyms = await repository.myGyms();
    expect([for (final g in gyms) g.isPendingApproval], [false, true, false]);
  });

  /// The status is read from the raw JSON, not from the generated model, so it
  /// does not matter whether the model types `membershipStatus` (#539) or keeps
  /// it in `additionalProperties`: the same rows give the same answer.
  test('the status is read from the raw answer, in any case', () async {
    await build([
      _gym('g1', 'Alpha', current: true, status: 'active'),
      _gym('g2', 'Beta', status: 'pending'),
      _gym('g3', 'Gamma', status: 'Pending'),
    ]);
    final gyms = await repository.myGyms();
    expect([for (final g in gyms) g.isPendingApproval], [false, true, true]);
  });

  test('an unreadable answer is an error, not an empty list', () async {
    await build([]);
    adapter = FakeHttpAdapter((r) => jsonBody(200, ok({'not': 'a list'})));
    final other = RealGymSwitcherRepository(
      apiContainer(adapter).read(gymsApiProvider),
      SessionApi(
        AuthApi(
          createApiDio(
            baseUrl: 'http://api.test',
            tokens: InMemoryTokenProvider(),
            language: () => 'en',
            adapter: adapter,
          ),
        ),
        SessionTokens(
          store: MemoryRefreshStore('r'),
          refresh: (_) => throw StateError('unused'),
          switchWorkspace: (_, _) => throw StateError('unused'),
        ),
      ),
    );
    expect(other.myGyms(), throwsA(isA<ApiException>()));
  });

  test('switching calls switch-workspace', () async {
    await build([_gym('g1', 'Alpha', current: true), _gym('g2', 'Beta')]);
    await repository.switchTo('g2');
    expect(paths(), contains('/api/v1/Auth/switch-workspace'));
  });

  test('a refused switch throws', () async {
    await build([_gym('g2', 'Beta')], switchRefused: true);
    expect(repository.switchTo('g2'), throwsA(isA<ApiException>()));
  });
}
