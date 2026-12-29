import 'package:flutter/foundation.dart' show visibleForTesting;
import 'package:flutter_riverpod/flutter_riverpod.dart';

/// The id of the gym the member's session is in (`workspace_id` of the
/// session). Every gym-scoped provider watches it, so a switch reloads or
/// clears what belongs to the gym that was left: `ref.watch(activeGymIdProvider)`
/// at the top of the provider is enough. Only a successful switch changes it.
///
/// Sign-in and restore set it from the gym the session is in; sign-out clears it.
final activeGymIdProvider = NotifierProvider<ActiveGymIdNotifier, String?>(
  ActiveGymIdNotifier.new,
);

class ActiveGymIdNotifier extends Notifier<String?> {
  /// The gym before sign-in decides: none. Tests start in the first demo gym (`test/flutter_test_config.dart`).
  @visibleForTesting
  static String? initial;

  @override
  String? build() => initial;

  void set(String? workspaceId) => state = workspaceId;
}

/// Ids of the gyms the member left in this session. The server stops listing a
/// gym once the membership ends; this keeps the list right until it is read
/// again, so a left gym can never be chosen or opened.
final leftGymIdsProvider = NotifierProvider<LeftGymIdsNotifier, Set<String>>(
  LeftGymIdsNotifier.new,
);

class LeftGymIdsNotifier extends Notifier<Set<String>> {
  @override
  Set<String> build() => const {};

  void add(String workspaceId) => state = {...state, workspaceId};

  void remove(String workspaceId) => state = {...state}..remove(workspaceId);
}
