import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/leave_gym/leave_gym_models.dart';
import 'package:gymhive/features/leave_gym/leave_gym_repository.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart'
    show sessionApiProvider;
import 'package:gymhive/infrastructure/api/gyms_api.dart' show gymsApiProvider;

final leaveGymRepositoryProvider = Provider<LeaveGymRepository>(
  (ref) => RealLeaveGymRepository(
    ref.watch(gymsApiProvider),
    ref.watch(sessionApiProvider),
  ),
);

/// The gym the page is about: the active gym when the page opens. It is read,
/// not watched: after leaving, the active gym becomes the next one, and the
/// page must keep saying which gym the member left.
final leaveGymInfoProvider = FutureProvider.autoDispose<LeaveGymInfo>((ref) {
  final gymId = ref.read(activeGymIdProvider);
  if (gymId == null) throw StateError('no active gym');
  return ref.watch(leaveGymRepositoryProvider).currentGym(gymId);
});

/// The member's choice about their content. Keep is the safe default.
final contentChoiceProvider =
    NotifierProvider.autoDispose<ContentChoiceNotifier, ContentChoice>(
      ContentChoiceNotifier.new,
    );

class ContentChoiceNotifier extends Notifier<ContentChoice> {
  @override
  ContentChoice build() => ContentChoice.keep;

  void choose(ContentChoice choice) => state = choice;
}

enum LeaveStatus { idle, leaving, left, failure }

final leaveGymProvider =
    NotifierProvider.autoDispose<LeaveGymNotifier, LeaveStatus>(
      LeaveGymNotifier.new,
    );

/// The gym the session moved to after leaving, or null when there is none.
final leaveNextGymProvider = NotifierProvider<LeaveNextGymNotifier, NextGym?>(
  LeaveNextGymNotifier.new,
);

class LeaveNextGymNotifier extends Notifier<NextGym?> {
  @override
  NextGym? build() => null;

  void set(NextGym? gym) => state = gym;
}

/// True while [LeaveGymNotifier.retrySwitch] runs.
final retryingSwitchProvider = NotifierProvider<RetryingSwitchNotifier, bool>(
  RetryingSwitchNotifier.new,
);

class RetryingSwitchNotifier extends Notifier<bool> {
  @override
  bool build() => false;

  void set(bool value) => state = value;
}

class LeaveGymNotifier extends Notifier<LeaveStatus> {
  /// Why the last [leave] failed, for the message.
  Object? error;

  @override
  LeaveStatus build() => LeaveStatus.idle;

  /// Tries again to move the session to the next gym after a failed switch.
  /// False when it failed, for the message.
  Future<bool> retrySwitch() async {
    final next = ref.read(leaveNextGymProvider);
    if (next == null || next.switched || ref.read(retryingSwitchProvider)) {
      return true;
    }
    // The page may close while the call runs; the result still has to land.
    final alive = ref.keepAlive();
    final retrying = ref.read(retryingSwitchProvider.notifier)..set(true);
    try {
      await ref.read(leaveGymRepositoryProvider).switchTo(next.workspaceId);
      ref
          .read(leaveNextGymProvider.notifier)
          .set(NextGym(workspaceId: next.workspaceId, name: next.name));
      ref.read(activeGymIdProvider.notifier).set(next.workspaceId);
      return true;
    } on Object {
      return false;
    } finally {
      retrying.set(false);
      alive.close();
    }
  }

  /// Leaves the active gym and updates the session: the gym is forgotten
  /// (nothing of it opens any more), and the session moves to the other
  /// active gym, or, with none left, to no gym at all (the router then sends
  /// the member to Join a gym).
  Future<void> leave() async {
    if (state == LeaveStatus.leaving) return;
    final leftId = ref.read(activeGymIdProvider);
    if (leftId == null) {
      state = LeaveStatus.failure;
      return;
    }
    // Going back must not drop the result: the gym is left either way.
    final alive = ref.keepAlive();
    state = LeaveStatus.leaving;
    error = null;
    try {
      final next = await ref
          .read(leaveGymRepositoryProvider)
          .leave(
            workspaceId: leftId,
            hideContent: ref.read(contentChoiceProvider) == ContentChoice.hide,
          );
      ref.read(leftGymIdsProvider.notifier).add(leftId);
      ref.read(leaveNextGymProvider.notifier).set(next);
      // The state is set before the session changes: with no gym left the
      // router leaves this page.
      state = LeaveStatus.left;
      // When the switch failed the member still left; the page offers a retry.
      if (next == null || next.switched) {
        ref.read(activeGymIdProvider.notifier).set(next?.workspaceId);
      }
      if (next == null) {
        ref
            .read(sessionProvider.notifier)
            .set(
              const SessionState(
                signedIn: true,
                membershipStatus: MembershipStatus.none,
              ),
            );
      }
    } on Object catch (e) {
      error = e;
      state = LeaveStatus.failure;
    } finally {
      alive.close();
    }
  }
}
