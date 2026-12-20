import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/leave_gym/leave_gym_models.dart';
import 'package:gymhive/features/leave_gym/leave_gym_repository.dart';

final leaveGymRepositoryProvider = Provider<LeaveGymRepository>(
  (ref) => FakeLeaveGymRepository(),
);

final leaveGymInfoProvider = FutureProvider.autoDispose<LeaveGymInfo>(
  (ref) => ref.watch(leaveGymRepositoryProvider).currentGym(),
);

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

class LeaveGymNotifier extends Notifier<LeaveStatus> {
  @override
  LeaveStatus build() => LeaveStatus.idle;

  Future<void> leave() async {
    if (state == LeaveStatus.leaving) return;
    state = LeaveStatus.leaving;
    try {
      await ref
          .read(leaveGymRepositoryProvider)
          .leave(
            hideContent: ref.read(contentChoiceProvider) == ContentChoice.hide,
          );
      state = LeaveStatus.left;
    } on Object {
      state = LeaveStatus.failure;
    }
  }
}
