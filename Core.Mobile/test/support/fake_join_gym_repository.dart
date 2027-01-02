import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/features/join_gym/join_gym_repository.dart';

/// Stands in for the API in tests only. Codes, so every state can be reached by hand (the code is trimmed and
/// upper-cased first, like the API does; the lookup refuses the same codes as the join): `WRONG` is invalid, `MEMBER` is a gym the member already belongs to,
/// `WAITING` is a gym whose approval the member is waiting for (the lookup says already a member, the join says
/// pending), `OFFLINE` fails the lookup without an answer,
/// `DENIED` is refused, `LIMIT` is rate limited, `APPROVE` is a gym where staff approve requests, `NOOPEN` joins
/// but the session cannot move, anything else is a gym that lets the member straight in.
class FakeJoinGymRepository implements JoinGymRepository {
  FakeJoinGymRepository({
    this.latency = const Duration(milliseconds: 600),
    this.status = RequestStatus.pending,
  });

  final Duration latency;

  /// What [requestStatus] answers: staff have not decided yet by default.
  final RequestStatus status;

  /// The codes sent and the gyms opened, in order.
  final joined = <String>[];
  final opened = <String>[];

  /// True while [openGym] is made to fail.
  bool openFails = false;

  /// The codes looked up, in order.
  final previewed = <String>[];

  @override
  Future<GymPreview> preview(String code) async {
    await Future<void>.delayed(latency);
    final clean = code.trim().toUpperCase();
    previewed.add(clean);
    if (clean == 'OFFLINE') throw Exception('offline');
    if (clean == 'WAITING') {
      throw const JoinException(JoinFailure.alreadyMember);
    }
    _refuse(clean);
    return GymPreview(
      code: clean,
      name: 'Foundry Athletic',
      address: '420 Harbor Rd, District 4',
      description: 'Strength and conditioning club.',
      requiresApproval: clean == 'APPROVE',
    );
  }

  void _refuse(String code) {
    switch (code) {
      case 'WRONG':
        throw const JoinException(JoinFailure.invalidCode);
      case 'MEMBER':
        throw const JoinException(JoinFailure.alreadyMember);
      case 'DENIED':
        throw const JoinException(JoinFailure.notAllowed);
      case 'LIMIT':
        throw const JoinException(JoinFailure.tooManyTries);
    }
  }

  @override
  Future<JoinResult> join(String code) async {
    await Future<void>.delayed(latency);
    joined.add(code);
    switch (code.trim().toUpperCase()) {
      case 'WRONG':
        throw const JoinException(JoinFailure.invalidCode);
      case 'MEMBER':
        throw const JoinException(JoinFailure.alreadyMember);
      case 'DENIED':
        throw const JoinException(JoinFailure.notAllowed);
      case 'LIMIT':
        throw const JoinException(JoinFailure.tooManyTries);
      case 'APPROVE':
      case 'WAITING':
        // The demo gym ids are the ones of the gym switcher: `g4` waits for approval.
        return const JoinResult(
          gymId: 'g4',
          outcome: JoinOutcome.pendingApproval,
        );
      case 'NOOPEN':
        return const JoinResult(gymId: 'g2', outcome: JoinOutcome.joined);
      default:
        opened.add('g2');
        return const JoinResult(
          gymId: 'g2',
          outcome: JoinOutcome.joined,
          opened: true,
        );
    }
  }

  @override
  Future<void> openGym(String gymId) async {
    await Future<void>.delayed(latency);
    if (openFails) throw const JoinException(JoinFailure.notOpened);
    opened.add(gymId);
  }

  @override
  Future<RequestStatus> requestStatus() async {
    await Future<void>.delayed(latency);
    return status;
  }
}
