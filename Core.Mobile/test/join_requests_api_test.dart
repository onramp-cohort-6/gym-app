import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/features/gym_directory/join_requests_providers.dart';
import 'package:gymhive/features/gym_directory/join_requests_repository.dart';
import 'package:gymhive/infrastructure/api/join_requests_api.dart'
    show ApiException;

import 'support/api_container.dart';
import 'support/fake_http.dart';

Map<String, Object?> _request(String id, String source) => {
  'id': id,
  'gymId': 'gym-$id',
  'gymName': 'Gym $id',
  'logoUrl': null,
  'source': source,
  'requestedAt': '20122026 09:30:00',
};

JoinRequestRepository _repository(FakeHttpAdapter adapter) =>
    apiContainer(adapter).read(joinRequestRepositoryProvider);

void main() {
  test('the app reads requests from the API', () {
    expect(
      _repository(okAdapter((_, _) => null)),
      isA<RealJoinRequestRepository>(),
    );
  });

  test('send posts the gym id and reads the request', () async {
    final adapter = okAdapter((_, _) => _request('r1', 'Directory'));
    final request = await _repository(adapter).send('gym-r1');

    final sent = adapter.requests.single;
    expect(sent.method, 'POST');
    expect(sent.path, '/api/v1/me/join-requests');
    expect(sent.data, '{"gymId":"gym-r1"}');
    expect(request.id, 'r1');
    expect(request.gymName, 'Gym r1');
    expect(request.source, JoinRequestSource.directory);
    expect(request.requestedAt, DateTime.utc(2026, 12, 20, 9, 30));
  });

  test('the list holds directory and code requests in order', () async {
    final adapter = okAdapter(
      (_, _) => {
        'items': [
          _request('a', 'Code'),
          _request('b', 'Directory'),
          _request('c', 'Later'),
        ],
      },
    );
    final requests = await _repository(adapter).mine();

    expect(adapter.requests.single.method, 'GET');
    expect([for (final r in requests) r.id], ['a', 'b', 'c']);
    expect(
      [for (final r in requests) r.source],
      [
        JoinRequestSource.code,
        JoinRequestSource.directory,
        JoinRequestSource.directory,
      ],
    );
  });

  test('cancel deletes the request', () async {
    final adapter = okAdapter((_, _) => null);
    await _repository(adapter).cancel('r1');

    expect(adapter.requests.single.method, 'DELETE');
    expect(adapter.requests.single.path, '/api/v1/me/join-requests/r1');
  });

  test('a refusal is an ApiException with the code', () async {
    final adapter = FakeHttpAdapter(
      (_) => jsonBody(409, {
        'status': false,
        'message': 'no',
        'code': 'JoinRequest.TooSoon',
        'errors': null,
        'payload': null,
      }),
    );

    await expectLater(
      _repository(adapter).send('g'),
      throwsA(
        isA<ApiException>().having(
          (e) => e.code,
          'code',
          'JoinRequest.TooSoon',
        ),
      ),
    );
  });
}
