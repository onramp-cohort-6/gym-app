import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/features/join_gym/join_gym_repository.dart';

final joinGymRepositoryProvider = Provider<JoinGymRepository>(
  (ref) => const FakeJoinGymRepository(),
);

/// `joined` is a member now; `pending` waits for staff approval.
enum JoinStatus { idle, finding, found, joining, joined, pending, failure }

/// Where the join screen stands. [preview] is set from `found` on.
class JoinState {
  const JoinState(this.status, {this.preview, this.failure, this.code});

  const JoinState.idle() : this(JoinStatus.idle);

  final JoinStatus status;
  final JoinPreview? preview;
  final JoinFailure? failure;

  /// The code that found [preview]; the join call sends the same one.
  final String? code;

  bool get isBusy =>
      status == JoinStatus.finding || status == JoinStatus.joining;
}

JoinFailure _failureOf(Object error) =>
    error is JoinException ? error.failure : JoinFailure.network;

final joinGymProvider =
    NotifierProvider.autoDispose<JoinGymNotifier, JoinState>(
      JoinGymNotifier.new,
    );

class JoinGymNotifier extends Notifier<JoinState> {
  @override
  JoinState build() => const JoinState.idle();

  Future<void> findGym(String code) async {
    state = const JoinState(JoinStatus.finding);
    try {
      final preview = await ref.read(joinGymRepositoryProvider).preview(code);
      state = JoinState(JoinStatus.found, preview: preview, code: code);
    } on Object catch (error) {
      state = JoinState(JoinStatus.failure, failure: _failureOf(error));
    }
  }

  Future<void> confirm() async {
    final preview = state.preview;
    final code = state.code;
    if (preview == null || code == null) return;
    state = JoinState(JoinStatus.joining, preview: preview, code: code);
    // A member who already has a gym keeps it while a second gym reviews the
    // request: only a member with no gym waits on the waiting screen.
    final hadGym = ref.read(sessionProvider).hasGym;
    try {
      final result = await ref.read(joinGymRepositoryProvider).join(code);
      final isPending = result.outcome == JoinOutcome.pendingApproval;
      state = JoinState(
        isPending ? JoinStatus.pending : JoinStatus.joined,
        preview: preview,
        code: code,
      );
      if (isPending) {
        ref
            .read(pendingGymProvider.notifier)
            .set(
              PendingGym(
                gymId: result.gymId,
                name: preview.gymName,
                logoUrl: preview.logoUrl,
              ),
            );
      } else {
        // The gym is the member's again if they had left it, and it becomes
        // the active one when the member had no gym (a member who has one
        // keeps it until they switch).
        ref.read(leftGymIdsProvider.notifier).remove(result.gymId);
        if (!hadGym) ref.read(activeGymIdProvider.notifier).set(result.gymId);
      }
      if (!(isPending && hadGym)) {
        ref
            .read(sessionProvider.notifier)
            .set(
              SessionState(
                signedIn: true,
                membershipStatus: isPending
                    ? MembershipStatus.pending
                    : MembershipStatus.active,
              ),
            );
      }
    } on Object catch (error) {
      state = JoinState(
        JoinStatus.failure,
        preview: preview,
        code: code,
        failure: _failureOf(error),
      );
    }
  }

  /// Back to the code field.
  void reset() => state = const JoinState.idle();
}

/// The gym whose approval the member is waiting for.
class PendingGym {
  const PendingGym({
    required this.gymId,
    required this.name,
    this.logoUrl,
    this.isRejected = false,
  });

  /// The gym id `POST /gyms/join` answered.
  final String gymId;
  final String name;
  final String? logoUrl;

  /// Staff declined the request.
  final bool isRejected;
}

final pendingGymProvider = NotifierProvider<PendingGymNotifier, PendingGym?>(
  PendingGymNotifier.new,
);

class PendingGymNotifier extends Notifier<PendingGym?> {
  @override
  PendingGym? build() => null;

  void set(PendingGym? gym) => state = gym;
}

/// Asks what staff decided. Approved: the session becomes active. Rejected:
/// the pending gym is marked so the screen can say so.
Future<RequestStatus> checkApproval(WidgetRef ref) async {
  final status = await ref.read(joinGymRepositoryProvider).requestStatus();
  switch (status) {
    case RequestStatus.approved:
      // The approved gym becomes the active one (the member had no gym).
      final approved = ref.read(pendingGymProvider);
      if (approved != null) {
        ref.read(leftGymIdsProvider.notifier).remove(approved.gymId);
        ref.read(activeGymIdProvider.notifier).set(approved.gymId);
      }
      ref.read(pendingGymProvider.notifier).set(null);
      ref
          .read(sessionProvider.notifier)
          .set(
            const SessionState(
              signedIn: true,
              membershipStatus: MembershipStatus.active,
            ),
          );
    case RequestStatus.rejected:
      final gym = ref.read(pendingGymProvider);
      if (gym != null) {
        ref
            .read(pendingGymProvider.notifier)
            .set(
              PendingGym(
                gymId: gym.gymId,
                name: gym.name,
                logoUrl: gym.logoUrl,
                isRejected: true,
              ),
            );
      }
    case RequestStatus.pending:
      break;
  }
  return status;
}

/// After a rejection: forget the request and go back to joining a gym.
void leaveRejectedRequest(WidgetRef ref) {
  ref.read(pendingGymProvider.notifier).set(null);
  ref
      .read(sessionProvider.notifier)
      .set(
        const SessionState(
          signedIn: true,
          membershipStatus: MembershipStatus.none,
        ),
      );
}
