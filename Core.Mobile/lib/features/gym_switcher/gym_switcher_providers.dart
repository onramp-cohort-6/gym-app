import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_models.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_repository.dart';

final gymSwitcherRepositoryProvider = Provider<GymSwitcherRepository>(
  (ref) => FakeGymSwitcherRepository(),
);

/// The gyms the member belongs to. Read again after every switch.
final myGymsProvider = FutureProvider.autoDispose<List<GymMembership>>(
  (ref) => ref.watch(gymSwitcherRepositoryProvider).myGyms(),
);

/// The gym being switched to, or null. Only one switch runs at a time.
final switchingGymProvider =
    NotifierProvider.autoDispose<SwitchingGymNotifier, String?>(
      SwitchingGymNotifier.new,
    );

class SwitchingGymNotifier extends Notifier<String?> {
  @override
  String? build() => null;

  /// True when the switch worked. Gym-scoped state (feed, chats, check-in) is
  /// dropped by the features that own it once they exist; today only the list
  /// here is read again.
  Future<bool> switchTo(String workspaceId) async {
    if (state != null) return false;
    state = workspaceId;
    try {
      await ref.read(gymSwitcherRepositoryProvider).switchTo(workspaceId);
      ref.invalidate(myGymsProvider);
      return true;
    } on Object {
      return false;
    } finally {
      state = null;
    }
  }
}
