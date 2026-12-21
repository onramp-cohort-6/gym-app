import 'package:gymhive/features/gym_switcher/gym_switcher_models.dart';

/// The calls the switcher needs: `GET /auth/my-workspaces` and
/// `POST /auth/switch-workspace`.
abstract interface class GymSwitcherRepository {
  Future<List<GymMembership>> myGyms();
  Future<void> switchTo(String workspaceId);
}

/// Stands in for the API: four demo gyms, one suspended and one waiting for approval. Switching
/// changes which one is current, so the list reflects it when read again.
class FakeGymSwitcherRepository implements GymSwitcherRepository {
  FakeGymSwitcherRepository({
    this.latency = const Duration(milliseconds: 600),
    List<GymMembership>? gyms,
  }) : _gyms =
           gyms ??
           const [
             GymMembership(
               workspaceId: 'g1',
               workspaceName: 'Demo Gym One',
               roleName: 'Member',
               isCurrent: true,
               isWorkspaceActive: true,
             ),
             GymMembership(
               workspaceId: 'g2',
               workspaceName: 'Demo Gym Two',
               displayName: 'Demo Gym Two (Harbor)',
               roleName: 'Member',
               isCurrent: false,
               isWorkspaceActive: true,
             ),
             GymMembership(
               workspaceId: 'g3',
               workspaceName: 'Demo Gym Three',
               roleName: 'Member',
               isCurrent: false,
               isWorkspaceActive: false,
             ),
             GymMembership(
               workspaceId: 'g4',
               workspaceName: 'Demo Gym Four',
               roleName: 'Member',
               isCurrent: false,
               isWorkspaceActive: true,
               isPendingApproval: true,
             ),
           ];

  final Duration latency;
  List<GymMembership> _gyms;

  @override
  Future<List<GymMembership>> myGyms() async {
    await Future<void>.delayed(latency);
    return List.unmodifiable(_gyms);
  }

  @override
  Future<void> switchTo(String workspaceId) async {
    await Future<void>.delayed(latency);
    _gyms = [
      for (final gym in _gyms)
        gym.copyWith(isCurrent: gym.workspaceId == workspaceId),
    ];
  }
}
