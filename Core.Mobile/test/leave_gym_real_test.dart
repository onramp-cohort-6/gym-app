import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/features/leave_gym/leave_gym_repository.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';
import 'package:gymhive/l10n/generated/app_localizations_en.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';
import 'support/session_support.dart';

Map<String, Object?> _gym(
  String id,
  String name, {
  bool current = false,
  int kind = 1,
}) => {
  'workspaceId': id,
  'workspaceName': name,
  'roleId': 'r',
  'roleName': 'Member',
  'roleLevel': 3,
  'isCurrent': current,
  'isWorkspaceActive': true,
  'kind': kind,
  // Required by the API after #539; an unknown key is ignored before it.
  'membershipStatus': 'Active',
  'displayName': null,
  'logoUrl': null,
  'timeZone': null,
  'currency': null,
};

/// `RealLeaveGymRepository` over a fake network.
void main() {
  late FakeHttpAdapter adapter;
  late LeaveGymRepository repository;

  Future<void> build({
    List<Map<String, Object?>>? gyms,
    int leaveStatus = 200,
    String? leaveCode,
    bool switchFails = false,
  }) async {
    adapter = FakeHttpAdapter((r) {
      if (r.path == '/api/v1/Auth/my-workspaces') {
        return jsonBody(
          200,
          ok(
            gyms ??
                [
                  _gym('g-b', 'Zeta Gym'),
                  _gym('g-a', 'Alpha Gym'),
                  _gym('g-1', 'Harbor', current: true),
                  _gym('g-p', 'Personal', kind: 0),
                ],
          ),
        );
      }
      if (r.path.toLowerCase().endsWith('/gyms/mine/leave')) {
        return leaveStatus == 200
            ? jsonBody(
                200,
                ok({'leftAt': '21122026 09:00:00', 'contentHidden': true}),
              )
            : jsonBody(leaveStatus, {'status': false, 'code': leaveCode});
      }
      if (switchFails && r.path.endsWith('/switch-workspace')) {
        return jsonBody(500, {'status': false, 'code': 'Server.Error'});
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
    repository = RealLeaveGymRepository(
      apiContainer(adapter).read(gymsApiProvider),
      SessionApi(authApi, tokens),
    );
  }

  List<String> paths() => [for (final r in adapter.requests) r.path];

  test('the page gets the gym name from the member gyms', () async {
    await build();
    expect((await repository.currentGym('g-1')).gymName, 'Harbor');
  });

  test('a pending gym is never the next gym', () async {
    await build(
      gyms: [
        {..._gym('g-a', 'Alpha Gym'), 'membershipStatus': 'Pending'},
        _gym('g-b', 'Zeta Gym'),
        _gym('g-1', 'Harbor', current: true),
      ],
    );
    final next = await repository.leave(workspaceId: 'g-1', hideContent: true);
    expect(next?.workspaceId, 'g-b');
  });

  test('when the only other gym is pending the member goes to join', () async {
    await build(
      gyms: [
        {..._gym('g-a', 'Alpha Gym'), 'membershipStatus': 'Pending'},
        _gym('g-1', 'Harbor', current: true),
      ],
    );
    final next = await repository.leave(workspaceId: 'g-1', hideContent: true);
    expect(next, isNull);
    expect(paths().where((p) => p.endsWith('/switch-workspace')), isEmpty);
  });

  test('leaving reads the others first, leaves, then switches', () async {
    await build();
    final next = await repository.leave(workspaceId: 'g-1', hideContent: true);
    // The first active gym alphabetically, never the Personal workspace.
    expect((next!.workspaceId, next.name), ('g-a', 'Alpha Gym'));
    expect(paths(), [
      '/api/v1/Auth/my-workspaces',
      '/api/v1/gyms/mine/leave',
      '/api/v1/Auth/switch-workspace',
    ]);
    final leave = adapter.requests[1];
    expect(leave.method, 'POST');
    expect(leave.data.toString(), contains('hideMyContent'));
  });

  /// The leave is done once the server answered: a failed switch afterwards
  /// is reported as a pending switch, never as a failed leave.
  test('a failed switch after the leave is not a failed leave', () async {
    await build(switchFails: true);
    final next = await repository.leave(workspaceId: 'g-1', hideContent: false);
    expect(next!.workspaceId, 'g-a');
    expect(next.switched, isFalse);
    expect(paths(), contains('/api/v1/gyms/mine/leave'));
  });

  test('with no other gym nothing is switched', () async {
    await build(gyms: [_gym('g-1', 'Harbor', current: true)]);
    expect(
      await repository.leave(workspaceId: 'g-1', hideContent: false),
      isNull,
    );
    expect(paths(), isNot(contains('/api/v1/Auth/switch-workspace')));
  });

  test('a refusal is thrown with its code and its own message', () async {
    final l10n = AppLocalizationsEn();
    for (final (code, message) in [
      ('Workspace.SoleAdmin', l10n.leaveErrorSoleAdmin),
      ('Coach.HasFutureSessions', l10n.leaveErrorCoachSessions),
    ]) {
      await build(leaveStatus: 409, leaveCode: code);
      await expectLater(
        repository.leave(workspaceId: 'g-1', hideContent: false),
        throwsA(
          isA<ApiException>()
              .having((e) => e.code, 'code', code)
              .having((e) => apiErrorMessage(l10n, e), 'message', message),
        ),
      );
      expect(paths(), isNot(contains('/api/v1/Auth/switch-workspace')));
    }
  });
}
