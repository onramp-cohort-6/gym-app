import 'package:gymhive/features/leave_gym/leave_gym_models.dart';

/// The calls the screen needs. The real ones are not in the S0.1 stubs yet:
/// the active gym comes from `GET /auth/my-workspaces`, leaving from the
/// membership endpoints once they exist.
abstract interface class LeaveGymRepository {
  /// The gym [workspaceId], the member's active one: its name is on the page.
  Future<LeaveGymInfo> currentGym(String workspaceId);

  /// Ends the membership of [workspaceId]. [hideContent] asks to hide the
  /// member's posts, comments and chat messages from other members. Answers
  /// the other active gym the session now lands in, or null when the member
  /// has no other active gym.
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  });
}

/// Stands in for the API. It knows the demo gyms of the gym switcher and which
/// of them the member belongs to ([memberOf]); leaving removes the gym, so the
/// next gym is never one the member already left.
class FakeLeaveGymRepository implements LeaveGymRepository {
  FakeLeaveGymRepository({
    this.latency = const Duration(milliseconds: 600),
    Set<String>? memberOf,
  }) : memberOf = memberOf ?? {'g1', 'g2'};

  final Duration latency;

  /// The ids of the active gyms the member belongs to.
  final Set<String> memberOf;

  /// The names of the demo gyms, by id.
  static const names = {
    'g1': 'Demo Gym One',
    'g2': 'Demo Gym Two (Harbor)',
    'g4': 'Demo Gym Four',
  };

  /// What the last [leave] call asked for, so tests can check it.
  bool? lastHideContent;

  /// The gym id of the last [leave] call.
  String? lastWorkspaceId;

  @override
  Future<LeaveGymInfo> currentGym(String workspaceId) async {
    await Future<void>.delayed(latency);
    return LeaveGymInfo(gymName: names[workspaceId] ?? 'Demo Gym');
  }

  @override
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  }) async {
    await Future<void>.delayed(latency);
    lastHideContent = hideContent;
    lastWorkspaceId = workspaceId;
    memberOf.remove(workspaceId);
    final remaining = (memberOf.toList()..sort());
    return remaining.isEmpty
        ? null
        : NextGym(
            workspaceId: remaining.first,
            name: names[remaining.first] ?? 'Demo Gym',
          );
  }
}
