/// Why a join call failed.
enum JoinFailure {
  invalidCode,
  alreadyMember,
  notAllowed,
  tooManyTries,
  network,

  /// The member is in the gym, but the session could not be moved to it. Retry with `openJoinedGym`.
  notOpened,
  failed,
}

/// Thrown by a [JoinGymRepository]; never leaves the feature.
class JoinException implements Exception {
  const JoinException(this.failure);
  final JoinFailure failure;
}

/// Where a pending request stands. Shaped like the membership status of the
/// S0.1 stub `MyGymDto`.
enum RequestStatus { pending, approved, rejected }

/// The membership after a confirmed join.
enum JoinOutcome { joined, pendingApproval }

/// The answer of `POST /gyms/join`: the gym id and what the member's membership is now. [opened] is true when the
/// session already moved to the gym (an active join), false when it did not (a pending join, or a move that failed).
class JoinResult {
  const JoinResult({
    required this.gymId,
    required this.outcome,
    this.opened = false,
  });

  final String gymId;
  final JoinOutcome outcome;
  final bool opened;
}
