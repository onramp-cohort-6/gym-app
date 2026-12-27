import 'package:gymhive/features/auth/gym_choice.dart';
import 'package:gymhive/features/leave_gym/leave_gym_models.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

/// The calls the screen needs: the gym's name from `GET /auth/my-workspaces`
/// and leaving through `POST /gyms/mine/leave`.
abstract interface class LeaveGymRepository {
  /// The gym [workspaceId], the member's active one: its name is on the page.
  Future<LeaveGymInfo> currentGym(String workspaceId);

  /// Ends the membership of [workspaceId]. [hideContent] asks to hide the
  /// member's posts, comments and chat messages from other members. Answers
  /// the other active gym the session now lands in, or null when the member
  /// has no other active gym. Throws `ApiException` when the server refuses
  /// (`Workspace.SoleAdmin`, `Coach.HasFutureSessions`).
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  });

  /// Moves the session to [workspaceId] (the retry after a failed switch).
  Future<void> switchTo(String workspaceId);
}

/// Leaving over the API. The leave always acts on the SESSION gym, so the
/// session must be in [workspaceId] (it is: the page is about the active gym).
class RealLeaveGymRepository implements LeaveGymRepository {
  RealLeaveGymRepository(this._gyms, this._session);

  final GymsApi _gyms;
  final SessionApi _session;

  static String _name(WorkspaceMembershipResponse w) =>
      w.displayName ?? w.workspaceName;

  @override
  Future<LeaveGymInfo> currentGym(String workspaceId) async {
    final gym = (await _gyms.myGyms())
        .where((w) => w.workspaceId == workspaceId)
        .firstOrNull;
    return LeaveGymInfo(
      gymName: gym == null ? '' : _name(gym),
      logoUrl: gym?.logoUrl,
    );
  }

  @override
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  }) async {
    // The other gyms are read first: once the membership ends, the session
    // gym no longer answers.
    final others = [
      for (final w in await _gyms.myGyms())
        if (w.workspaceId != workspaceId) w,
    ];
    final next = chooseGym([for (final w in others) _asNotCurrent(w)]);
    await _gyms.leave(hideMyContent: hideContent);
    final nextId = next.gymId;
    if (nextId == null) return null;
    final gym = others.firstWhere((w) => w.workspaceId == nextId);
    // The leave is done. A failed switch must not turn it into a failure.
    try {
      await _session.switchTo(nextId);
    } on Object {
      return NextGym(workspaceId: nextId, name: _name(gym), switched: false);
    }
    return NextGym(workspaceId: nextId, name: _name(gym));
  }

  @override
  Future<void> switchTo(String workspaceId) => _session.switchTo(workspaceId);

  /// `chooseGym` keeps the session's own gym; here that gym is the one being
  /// left, so every candidate is judged by name alone.
  static WorkspaceMembershipResponse _asNotCurrent(
    WorkspaceMembershipResponse w,
  ) => WorkspaceMembershipResponse(
    workspaceId: w.workspaceId,
    workspaceName: w.workspaceName,
    roleId: w.roleId,
    roleName: w.roleName,
    roleLevel: w.roleLevel,
    isCurrent: false,
    isWorkspaceActive: w.isWorkspaceActive,
    kind: w.kind,
    displayName: w.displayName,
  );
}
