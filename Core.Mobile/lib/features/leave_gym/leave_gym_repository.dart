import 'package:gymhive/features/leave_gym/leave_gym_models.dart';

/// The calls the screen needs. The real ones are not in the S0.1 stubs yet:
/// the active gym comes from `GET /auth/my-workspaces`, leaving from the
/// membership endpoints once they exist.
abstract interface class LeaveGymRepository {
  Future<LeaveGymInfo> currentGym();

  /// Ends the membership. [hideContent] asks to hide the member's posts,
  /// comments and chat messages from other members.
  Future<void> leave({required bool hideContent});
}

class FakeLeaveGymRepository implements LeaveGymRepository {
  FakeLeaveGymRepository({
    this.latency = const Duration(milliseconds: 600),
    this.gymName = 'Demo Gym One',
  });

  final Duration latency;
  final String gymName;

  /// What the last [leave] call asked for, so tests can check it.
  bool? lastHideContent;

  @override
  Future<LeaveGymInfo> currentGym() async {
    await Future<void>.delayed(latency);
    return LeaveGymInfo(gymName: gymName);
  }

  @override
  Future<void> leave({required bool hideContent}) async {
    await Future<void>.delayed(latency);
    lastHideContent = hideContent;
  }
}
