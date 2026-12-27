import 'package:gymhive/infrastructure/api/gyms_api.dart';

/// The gym a new session should be in.
class GymChoice {
  const GymChoice({this.gymId, this.switchTo = false});

  /// The gym to use; null when the member has no active gym (the join screen).
  final String? gymId;

  /// True when the session is not in [gymId] yet and must be switched to it.
  final bool switchTo;
}

/// The API's `kind` value of a gym (a Managed workspace). A Personal workspace is 0.
const _managedKind = 1;

/// True for a gym; false for the member's Personal workspace.
bool isGymWorkspace(WorkspaceMembershipResponse w) =>
    w.kind.value == _managedKind;

/// A session that opened on a gym keeps that gym. One that opened on the Personal workspace (or on a gym that is
/// suspended) goes to the first active gym alphabetically. A gym the member has only asked to join (pending) is
/// never chosen: the API refuses to switch into it. Without an active gym there is none.
GymChoice chooseGym(List<MyGymEntry> entries) {
  final gyms = [
    for (final e in entries)
      if (e.gym.kind.value == _managedKind &&
          e.gym.isWorkspaceActive &&
          !e.pending)
        e.gym,
  ];
  if (gyms.isEmpty) return const GymChoice();
  for (final gym in gyms) {
    if (gym.isCurrent) return GymChoice(gymId: gym.workspaceId);
  }
  String name(WorkspaceMembershipResponse w) =>
      (w.displayName ?? w.workspaceName).toLowerCase();
  gyms.sort((a, b) {
    final byName = name(a).compareTo(name(b));
    return byName != 0 ? byName : a.workspaceId.compareTo(b.workspaceId);
  });
  return GymChoice(gymId: gyms.first.workspaceId, switchTo: true);
}
