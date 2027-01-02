import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/features/join_gym/join_gym_repository.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';
import 'support/session_support.dart';

/// `RealJoinGymRepository` over a fake network: which calls an answer leads to, and how a failure is read.
void main() {
  late FakeHttpAdapter adapter;
  late JoinGymRepository repository;

  Future<void> build({
    required Object joinPayload,
    int joinStatus = 200,
    String? joinCode,
    int switchStatus = 200,
  }) async {
    adapter = FakeHttpAdapter((request) {
      if (request.path == '/api/v1/Gyms/join' ||
          request.path == '/api/v1/gyms/join/preview') {
        return joinStatus == 200
            ? jsonBody(200, ok(joinPayload))
            : jsonBody(joinStatus, {'status': false, 'code': joinCode});
      }
      // /Auth/switch-workspace
      return switchStatus == 200
          ? jsonBody(
              200,
              ok({
                'accessToken': fakeJwt(
                  DateTime.now().add(const Duration(hours: 1)),
                  'new',
                ),
                'refreshToken': 'refresh-new',
              }),
            )
          : jsonBody(503, <String, Object?>{'status': false});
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
    final gyms = apiContainer(adapter).read(gymsApiProvider);
    repository = RealJoinGymRepository(gyms, SessionApi(authApi, tokens));
  }

  Future<JoinFailure?> failureOf(String code) async {
    try {
      await repository.join(code);
    } on JoinException catch (e) {
      return e.failure;
    }
    return null;
  }

  List<String> paths() => [for (final r in adapter.requests) r.path];

  test('an active join sends the code, then switches to the gym', () async {
    await build(joinPayload: {'gymId': 'g-9', 'status': 'Active'});
    final result = await repository.join(' ABCD2345 ');
    expect(result.outcome, JoinOutcome.joined);
    expect(result.gymId, 'g-9');
    expect(result.opened, isTrue);
    expect(paths(), ['/api/v1/Gyms/join', '/api/v1/Auth/switch-workspace']);
    expect(adapter.requests.first.data, {'code': 'ABCD2345'});
    expect(adapter.requests.last.data, {
      'refreshToken': 'refresh-old',
      'workspaceId': 'g-9',
    });
  });

  test('a pending join does not switch', () async {
    await build(joinPayload: {'gymId': 'g-4', 'status': 'Pending'});
    final result = await repository.join('ABCD2345');
    expect(result.outcome, JoinOutcome.pendingApproval);
    expect(result.opened, isFalse);
    expect(paths(), ['/api/v1/Gyms/join']);
  });

  test(
    'a failed switch after a join is kept apart, and can be retried',
    () async {
      await build(
        joinPayload: {'gymId': 'g-9', 'status': 'Active'},
        switchStatus: 503,
      );
      final result = await repository.join('ABCD2345');
      expect(result.outcome, JoinOutcome.joined);
      expect(result.opened, isFalse);
      await expectLater(
        repository.openGym('g-9'),
        throwsA(
          isA<JoinException>().having(
            (e) => e.failure,
            'failure',
            JoinFailure.notOpened,
          ),
        ),
      );
    },
  );

  test('failures are read from the status and the API code', () async {
    await build(
      joinPayload: const {},
      joinStatus: 404,
      joinCode: 'Gym.InvalidJoinCode',
    );
    expect(await failureOf('x'), JoinFailure.invalidCode);
    expect(paths(), ['/api/v1/Gyms/join']);

    await build(
      joinPayload: const {},
      joinStatus: 409,
      joinCode: 'Gym.AlreadyMember',
    );
    expect(await failureOf('x'), JoinFailure.alreadyMember);

    await build(
      joinPayload: const {},
      joinStatus: 403,
      joinCode: 'Gym.JoinNotAllowed',
    );
    expect(await failureOf('x'), JoinFailure.notAllowed);

    await build(joinPayload: const {}, joinStatus: 429);
    expect(await failureOf('x'), JoinFailure.tooManyTries);

    await build(joinPayload: const {}, joinStatus: 500);
    expect(await failureOf('x'), JoinFailure.failed);
  });

  /// The lookup posts the code to the preview route and maps the answer; it never calls the join route.
  test('a preview reads the gym and joins nothing', () async {
    await build(
      joinPayload: {
        'gymName': 'Foundry',
        'logoUrl': null,
        'address': 'Harbor Rd',
        'description': null,
        'codeKind': 'Gym',
        'requiresApproval': true,
      },
    );
    final preview = await repository.preview(' abcd2345 ');
    expect(preview.name, 'Foundry');
    expect(preview.address, 'Harbor Rd');
    expect(preview.requiresApproval, isTrue);
    expect(preview.code, 'abcd2345');
    expect(paths(), ['/api/v1/gyms/join/preview']);
  });
}
