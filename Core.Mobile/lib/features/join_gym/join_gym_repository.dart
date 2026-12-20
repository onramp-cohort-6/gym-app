import 'package:gymhive/features/join_gym/join_gym_models.dart';

/// The join calls the screens need. The real one will call
/// `POST /gyms/join/preview` and `POST /gyms/join`.
abstract interface class JoinGymRepository {
  Future<JoinPreview> preview(String code);

  /// Confirms the join. [JoinOutcome.pendingApproval] when staff must approve.
  Future<JoinResult> join(String code);

  /// What staff decided about the pending request so far.
  Future<RequestStatus> requestStatus();
}

/// Stands in for the API. Codes, so every state can be reached by hand (the
/// code is trimmed and upper-cased first, like the API does):
/// `WRONG` is invalid, `MEMBER` is a gym the member already belongs to,
/// `APPROVE` is a gym where staff approve requests, `INVITE` is a member
/// invite code, anything else is a gym that lets the member straight in.
class FakeJoinGymRepository implements JoinGymRepository {
  const FakeJoinGymRepository({
    this.latency = const Duration(milliseconds: 600),
    this.status = RequestStatus.pending,
  });

  final Duration latency;

  /// What [requestStatus] answers: staff have not decided yet by default.
  final RequestStatus status;

  @override
  Future<JoinPreview> preview(String code) async {
    await Future<void>.delayed(latency);
    switch (code.trim().toUpperCase()) {
      case 'WRONG':
        throw const JoinException(JoinFailure.invalidCode);
      case 'MEMBER':
        throw const JoinException(JoinFailure.alreadyMember);
      case 'APPROVE':
        return const JoinPreview(
          gymName: 'Demo Gym (approval)',
          address: '1 Example Street',
          description: 'A demo gym where staff approve each request.',
          codeKind: JoinCodeKind.gym,
          requiresApproval: true,
        );
      case 'INVITE':
        return const JoinPreview(
          gymName: 'Demo Gym (invite)',
          address: '2 Example Street',
          codeKind: JoinCodeKind.member,
          requiresApproval: false,
        );
      default:
        return const JoinPreview(
          gymName: 'Demo Gym',
          address: '3 Example Street',
          description: 'A demo gym that lets members in straight away.',
          codeKind: JoinCodeKind.gym,
          requiresApproval: false,
        );
    }
  }

  @override
  Future<JoinResult> join(String code) async {
    final preview = await this.preview(code);
    // The demo gym ids are the ones of the gym switcher: `g4` is the gym that
    // waits for approval, any other code lets the member into `g2`.
    return preview.requiresApproval
        ? const JoinResult(gymId: 'g4', outcome: JoinOutcome.pendingApproval)
        : const JoinResult(gymId: 'g2', outcome: JoinOutcome.joined);
  }

  @override
  Future<RequestStatus> requestStatus() async {
    await Future<void>.delayed(latency);
    return status;
  }
}
