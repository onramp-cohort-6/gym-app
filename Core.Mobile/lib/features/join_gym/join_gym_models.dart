/// Which code a preview matched: the gym's own code or a member's invite code.
enum JoinCodeKind { gym, member }

/// What the join screen shows before the member confirms. Shaped like the
/// S0.1 stub `JoinPreviewDto`, plus [requiresApproval]: the gym's staff must
/// approve the request before the member gets in.
class JoinPreview {
  const JoinPreview({
    required this.gymName,
    required this.codeKind,
    required this.requiresApproval,
    this.logoUrl,
    this.address,
    this.description,
  });

  final String gymName;
  final String? logoUrl;
  final String? address;
  final String? description;
  final JoinCodeKind codeKind;
  final bool requiresApproval;
}

/// Why a join call failed.
enum JoinFailure { invalidCode, alreadyMember, network }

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

/// The answer of `POST /gyms/join`: the gym id (the contract's only field) and
/// what the member's membership is now.
class JoinResult {
  const JoinResult({required this.gymId, required this.outcome});

  final String gymId;
  final JoinOutcome outcome;
}
