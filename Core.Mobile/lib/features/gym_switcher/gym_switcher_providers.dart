import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/memberships_changed_provider.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_models.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_repository.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart'
    show sessionApiProvider;
import 'package:gymhive/infrastructure/api/gyms_api.dart' show gymsApiProvider;

final gymSwitcherRepositoryProvider = Provider<GymSwitcherRepository>(
  (ref) => RealGymSwitcherRepository(
    ref.watch(gymsApiProvider),
    ref.watch(sessionApiProvider),
  ),
);

/// The gyms the member belongs to. Read again after every switch. The current
/// gym is marked from [activeGymIdProvider], the one value the whole app
/// follows, and a gym the member left is not listed.
final myGymsProvider = FutureProvider.autoDispose<List<GymMembership>>((
  ref,
) async {
  final activeId = ref.watch(activeGymIdProvider);
  final left = ref.watch(leftGymIdsProvider);
  // A join request sent or cancelled changes which gyms wait.
  ref.watch(membershipsChangedProvider);
  final gyms = await ref.watch(gymSwitcherRepositoryProvider).myGyms();
  return [
    for (final gym in gyms)
      if (!left.contains(gym.workspaceId))
        gym.copyWith(isCurrent: gym.workspaceId == activeId),
  ];
});

/// The gym being switched to, or null. Only one switch runs at a time.
final switchingGymProvider =
    NotifierProvider.autoDispose<SwitchingGymNotifier, String?>(
      SwitchingGymNotifier.new,
    );

class SwitchingGymNotifier extends Notifier<String?> {
  @override
  String? build() => null;

  /// True when the switch worked. It sets [activeGymIdProvider]; every
  /// gym-scoped provider watches that, so the data of the gym that was left is
  /// reloaded for the new one.
  Future<bool> switchTo(String workspaceId) async {
    if (state != null) return false;
    // The page may close while the call runs. The session still moves, so the
    // app has to follow it.
    final alive = ref.keepAlive();
    state = workspaceId;
    try {
      await ref.read(gymSwitcherRepositoryProvider).switchTo(workspaceId);
      ref.read(activeGymIdProvider.notifier).set(workspaceId);
      ref.invalidate(myGymsProvider);
      return true;
    } on Object {
      return false;
    } finally {
      state = null;
      alive.close();
    }
  }
}
