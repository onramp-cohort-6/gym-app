import 'package:gymhive/features/leave_gym/leave_gym_models.dart';
import 'package:gymhive/features/leave_gym/leave_gym_repository.dart';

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

  /// The gym ids [switchTo] was asked for.
  final switched = <String>[];

  @override
  Future<void> switchTo(String workspaceId) async => switched.add(workspaceId);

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
