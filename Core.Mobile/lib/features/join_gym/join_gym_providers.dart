import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/pending_gym_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/gym_directory/join_requests_providers.dart';
import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/features/join_gym/join_gym_repository.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

export 'package:gymhive/app/pending_gym_provider.dart';

final joinGymRepositoryProvider = Provider<JoinGymRepository>(
  (ref) => RealJoinGymRepository(
    ref.watch(gymsApiProvider),
    ref.watch(sessionApiProvider),
  ),
);

/// Whether "Check status" can ask anything. Off until #268 gives the gym list a membership status.
final approvalCheckAvailableProvider = Provider<bool>((ref) => false);

/// `joined` is a member now and the app is in the gym; `pending` waits for staff approval.
enum JoinStatus { idle, finding, found, joining, joined, pending, failure }

/// Where the join screen stands.
class JoinState {
  const JoinState(this.status, {this.failure, this.gymId, this.preview});

  const JoinState.idle() : this(JoinStatus.idle);

  final JoinStatus status;
  final JoinFailure? failure;

  /// The gym the member joined but the session could not move to ([JoinFailure.notOpened]).
  final String? gymId;

  /// The gym the code belongs to, while the member decides ([JoinStatus.found], and [JoinStatus.joining] after
  /// the confirm).
  final GymPreview? preview;

  bool get isBusy =>
      status == JoinStatus.joining || status == JoinStatus.finding;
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

  /// Looks the code up. Nothing is joined until [confirm].
  Future<void> find(String code) async {
    if (state.isBusy) return;
    state = const JoinState(JoinStatus.finding);
    try {
      final preview = await ref.read(joinGymRepositoryProvider).preview(code);
      state = JoinState(JoinStatus.found, preview: preview);
    } on Object catch (error) {
      final failure = _failureOf(error);
      if (failure == JoinFailure.alreadyMember) {
        // The preview also answers this to someone waiting for approval, while
        // the join answers pending for them: only the join can tell.
        state = const JoinState.idle();
        await join(code);
        return;
      }
      state = JoinState(JoinStatus.failure, failure: failure);
    }
  }

  /// The member confirmed the gym they were shown.
  Future<void> confirm() async {
    final preview = state.preview;
    if (preview == null || state.isBusy) return;
    await join(preview.code);
  }

  Future<void> join(String code) async {
    if (state.isBusy) return;
    final preview = state.preview;
    state = JoinState(JoinStatus.joining, preview: preview);
    // A member who already has a gym keeps it while a second gym reviews the
    // request: only a member with no gym waits on the waiting screen.
    final hadGym = ref.read(sessionProvider).hasGym;
    try {
      final result = await ref.read(joinGymRepositoryProvider).join(code);
      if (result.outcome == JoinOutcome.pendingApproval) {
        _pending(result, hadGym: hadGym);
      } else if (result.opened) {
        _opened(result.gymId);
      } else {
        // In the gym, but the session did not move: offer to open it again. Nothing about the session changes.
        state = JoinState(
          JoinStatus.failure,
          failure: JoinFailure.notOpened,
          gymId: result.gymId,
        );
      }
    } on Object catch (error) {
      state = JoinState(
        JoinStatus.failure,
        failure: _failureOf(error),
        preview: preview,
      );
    }
  }

  /// Moves the session to a gym that was joined but not opened.
  Future<void> openJoinedGym() async {
    final gymId = state.gymId;
    if (gymId == null || state.isBusy) return;
    state = const JoinState(JoinStatus.joining);
    try {
      await ref.read(joinGymRepositoryProvider).openGym(gymId);
      _opened(gymId);
    } on Object catch (error) {
      state = JoinState(
        JoinStatus.failure,
        failure: _failureOf(error),
        gymId: gymId,
      );
    }
  }

  void _pending(JoinResult result, {required bool hadGym}) {
    state = const JoinState(JoinStatus.pending);
    ref.read(pendingGymProvider.notifier).set(PendingGym(gymId: result.gymId));
    // The session is not moved: a member with no gym goes to the waiting screen, one with a gym stays in it.
    if (!hadGym) {
      ref
          .read(sessionProvider.notifier)
          .set(
            const SessionState(
              signedIn: true,
              membershipStatus: MembershipStatus.pending,
            ),
          );
    }
  }

  void _opened(String gymId) {
    state = const JoinState(JoinStatus.joined);
    // The gym is the member's again if they had left it, and the session is in it now.
    ref.read(leftGymIdsProvider.notifier).remove(gymId);
    ref.read(activeGymIdProvider.notifier).set(gymId);
    ref
        .read(sessionProvider.notifier)
        .set(
          const SessionState(
            signedIn: true,
            membershipStatus: MembershipStatus.active,
          ),
        );
  }

  /// Back to the code field.
  void reset() => state = const JoinState.idle();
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

/// The gym the waiting screen shows. It is the one in memory when that has a
/// name. A restart, or a join that answered only the gym id, leaves the name and
/// logo out, so they are read from `GET /me/join-requests`. If that fails or
/// finds nothing, the screen shows without them.
final waitingGymProvider = FutureProvider.autoDispose<PendingGym?>((ref) async {
  final gym = ref.watch(pendingGymProvider);
  if (gym?.name != null) return gym;
  try {
    final requests = await ref.watch(joinRequestRepositoryProvider).mine();
    // Newest first. With a known gym, its own request; else the latest one.
    for (final request in requests) {
      if (gym == null || request.gymId == gym.gymId) {
        return PendingGym(
          gymId: request.gymId,
          name: request.gymName,
          logoUrl: request.logoUrl,
          isRejected: gym?.isRejected ?? false,
        );
      }
    }
  } on Object {
    // No name and logo: the plain waiting screen.
  }
  return gym;
}, retry: (_, _) => null);
