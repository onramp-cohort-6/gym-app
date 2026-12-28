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

/// The gym the session lands in after leaving, when the member has another
/// active one. The server picks it, like it does at sign-in.
class NextGym {
  const NextGym({
    required this.workspaceId,
    required this.name,
    this.switched = true,
  });

  final String workspaceId;
  final String name;

  /// False when the leave worked but moving the session to this gym failed:
  /// the member has left, and the switch can be tried again.
  final bool switched;
}
