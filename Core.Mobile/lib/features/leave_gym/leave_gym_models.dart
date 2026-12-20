/// The gym the member is about to leave. Shaped like the active gym of the
/// existing `GET /auth/my-workspaces` answer.
class LeaveGymInfo {
  const LeaveGymInfo({required this.gymName, this.logoUrl});

  final String gymName;
  final String? logoUrl;
}

/// What the member asked for besides leaving. Hiding is a request: the content
/// is hidden from other members, never deleted.
enum ContentChoice { keep, hide }

/// Why leaving failed.
class LeaveGymException implements Exception {
  const LeaveGymException();
}
