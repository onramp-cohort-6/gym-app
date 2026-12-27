import 'package:gymhive/features/auth/gym_choice.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_models.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

/// The calls the switcher needs: `GET /auth/my-workspaces` and
/// `POST /auth/switch-workspace`.
abstract interface class GymSwitcherRepository {
  Future<List<GymMembership>> myGyms();
  Future<void> switchTo(String workspaceId);
}

/// The switcher over the API. The list holds gyms only (never the Personal
/// workspace). A gym the member still waits to join is marked pending: the
/// server says so in `membershipStatus` (#539), and an answer without that
/// field means every gym is an active membership.
class RealGymSwitcherRepository implements GymSwitcherRepository {
  RealGymSwitcherRepository(this._gyms, this._session);

  final GymsApi _gyms;
  final SessionApi _session;

  @override
  Future<List<GymMembership>> myGyms() async => [
    for (final entry in await _gyms.myGymEntries())
      if (isGymWorkspace(entry.gym))
        GymMembership(
          workspaceId: entry.gym.workspaceId,
          workspaceName: entry.gym.workspaceName,
          roleName: entry.gym.roleName,
          isCurrent: entry.gym.isCurrent,
          isWorkspaceActive: entry.gym.isWorkspaceActive,
          isPendingApproval: entry.pending,
          displayName: entry.gym.displayName,
          logoUrl: entry.gym.logoUrl,
        ),
  ];

  @override
  Future<void> switchTo(String workspaceId) => _session.switchTo(workspaceId);
}
