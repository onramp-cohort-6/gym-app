import 'package:gymhive/features/leave_gym/leave_gym_models.dart';

/// The calls the screen needs. The real ones are not in the S0.1 stubs yet:
/// the active gym comes from `GET /auth/my-workspaces`, leaving from the
/// membership endpoints once they exist.
abstract interface class LeaveGymRepository {
  Future<LeaveGymInfo> currentGym();

  /// Ends the membership of [workspaceId]. [hideContent] asks to hide the
  /// member's posts, comments and chat messages from other members. Answers
  /// the other active gym the session now lands in, or null when the member
  /// has no other active gym.
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  });
}

class FakeLeaveGymRepository implements LeaveGymRepository {
  FakeLeaveGymRepository({
    this.latency = const Duration(milliseconds: 600),
    this.gymName = 'Demo Gym One',
    this.isOnlyGym = false,
  });

  final Duration latency;
  final String gymName;

  /// True when the member has no other active gym to land in.
  final bool isOnlyGym;

  /// What the last [leave] call asked for, so tests can check it.
  bool? lastHideContent;

  @override
  Future<LeaveGymInfo> currentGym() async {
    await Future<void>.delayed(latency);
    return LeaveGymInfo(gymName: gymName);
  }

  /// The gym id of the last [leave] call.
  String? lastWorkspaceId;

  @override
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  }) async {
    await Future<void>.delayed(latency);
    lastHideContent = hideContent;
    lastWorkspaceId = workspaceId;
    return isOnlyGym
        ? null
        : const NextGym(workspaceId: 'g2', name: 'Demo Gym Two (Harbor)');
  }
}
