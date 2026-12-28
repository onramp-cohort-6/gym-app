import 'package:gymhive/features/gym_directory/join_requests_repository.dart';
import 'package:gymhive/infrastructure/api/join_requests_api.dart'
    show ApiException, ApiFailureKind;

/// Stands in for the API in tests only.
class FakeJoinRequestRepository implements JoinRequestRepository {
  FakeJoinRequestRepository({
    this.latency = const Duration(milliseconds: 600),
    List<JoinRequest> requests = const [],
  }) : _requests = [...requests];

  final Duration latency;
  final List<JoinRequest> _requests;
  var _sent = 0;

  /// A join by code that waits for staff.
  static final sampleCodeRequest = JoinRequest(
    id: 'r-code',
    gymId: 'g4',
    gymName: 'Demo Gym (approval)',
    source: JoinRequestSource.code,
    requestedAt: DateTime.utc(2026, 12, 20, 9),
  );

  /// No timer for a zero latency, so a widget test can await the fake.
  Future<void> _wait() => latency == Duration.zero
      ? Future<void>.value()
      : Future<void>.delayed(latency);

  @override
  Future<JoinRequest> send(String gymId) async {
    await _wait();
    for (final request in _requests) {
      if (request.gymId == gymId) return request;
    }
    final fromDirectory = _requests.where(
      (r) => r.source == JoinRequestSource.directory,
    );
    if (fromDirectory.length >= 3) throw _refused(409, 'TooManyOpen');
    final request = JoinRequest(
      id: 'r${++_sent}',
      gymId: gymId,
      gymName: 'Demo Gym',
      source: JoinRequestSource.directory,
      requestedAt: DateTime.now().toUtc(),
    );
    _requests.insert(0, request);
    return request;
  }

  @override
  Future<List<JoinRequest>> mine() async {
    await _wait();
    return List.unmodifiable(_requests);
  }

  @override
  Future<void> cancel(String id) async {
    await _wait();
    final before = _requests.length;
    _requests.removeWhere((r) => r.id == id);
    if (_requests.length == before) throw _refused(404, 'NotFound');
  }

  static ApiException _refused(int status, String code) => ApiException(
    kind: ApiFailureKind.response,
    status: status,
    code: 'JoinRequest.$code',
  );
}
