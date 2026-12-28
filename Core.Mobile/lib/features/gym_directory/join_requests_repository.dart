import 'package:gymhive/infrastructure/api/directory_api.dart';

/// Where a waiting request came from.
enum JoinRequestSource { directory, code }

/// One of the member's waiting join requests.
class JoinRequest {
  const JoinRequest({
    required this.id,
    required this.gymId,
    required this.gymName,
    required this.source,
    required this.requestedAt,
    this.logoUrl,
  });

  final String id;
  final String gymId;
  final String gymName;
  final String? logoUrl;
  final JoinRequestSource source;
  final DateTime requestedAt;
}

/// The member's join requests. Every method throws [ApiException], with the
/// codes of the "Join requests" section of the contract.
abstract interface class JoinRequestRepository {
  /// True while the data is sample data. The screens then show a banner.
  bool get usesSampleData;

  /// `POST /me/join-requests`. A gym already waited for answers that request.
  Future<JoinRequest> send(String gymId);

  /// `GET /me/join-requests`: waiting ones only, newest first, from the
  /// directory and from a code.
  Future<List<JoinRequest>> mine();

  /// `DELETE /me/join-requests/{id}`.
  Future<void> cancel(String id);
}

/// Stands in for the API until it is connected (#615).
class FakeJoinRequestRepository implements JoinRequestRepository {
  FakeJoinRequestRepository({
    this.latency = const Duration(milliseconds: 600),
    List<JoinRequest> requests = const [],
  }) : _requests = [...requests];

  final Duration latency;
  final List<JoinRequest> _requests;
  var _sent = 0;

  /// A join by code that waits for staff, so the list is not empty in a debug
  /// build.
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
  bool get usesSampleData => true;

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
