import 'package:gymhive/infrastructure/api/join_requests_api.dart' as api;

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

/// The member's join requests. Every method throws [api.ApiException], with the
/// codes of the "Join requests" section of the contract.
abstract interface class JoinRequestRepository {
  /// `POST /me/join-requests`. A gym already waited for answers that request.
  Future<JoinRequest> send(String gymId);

  /// `GET /me/join-requests`: waiting ones only, newest first, from the
  /// directory and from a code.
  Future<List<JoinRequest>> mine();

  /// `DELETE /me/join-requests/{id}`.
  Future<void> cancel(String id);
}

/// The requests over the API.
class RealJoinRequestRepository implements JoinRequestRepository {
  RealJoinRequestRepository(this._api);

  final api.JoinRequestsApi _api;

  @override
  Future<JoinRequest> send(String gymId) async =>
      _request(await _api.send(gymId));

  @override
  Future<List<JoinRequest>> mine() async => [
    for (final dto in await _api.mine()) _request(dto),
  ];

  @override
  Future<void> cancel(String id) => _api.cancel(id);

  static JoinRequest _request(api.MyJoinRequestDto dto) => JoinRequest(
    id: dto.id,
    gymId: dto.gymId,
    gymName: dto.gymName,
    logoUrl: dto.logoUrl,
    // A source the app does not know yet reads as a directory request.
    source: dto.source == api.JoinRequestSource.code
        ? JoinRequestSource.code
        : JoinRequestSource.directory,
    requestedAt: api.parseApiTimestamp(dto.requestedAt),
  );
}
