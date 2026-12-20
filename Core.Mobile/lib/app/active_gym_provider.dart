import 'package:flutter_riverpod/flutter_riverpod.dart';

/// The id of the gym the member's session is in (`workspace_id` of the
/// session). Every gym-scoped provider watches it, so a switch reloads or
/// clears what belongs to the gym that was left: `ref.watch(activeGymIdProvider)`
/// at the top of the provider is enough. Only a successful switch changes it.
///
/// The fake starts in the first demo gym; the real value comes from the
/// session workspace when auth exists.
final activeGymIdProvider = NotifierProvider<ActiveGymIdNotifier, String?>(
  ActiveGymIdNotifier.new,
);

class ActiveGymIdNotifier extends Notifier<String?> {
  @override
  String? build() => 'g1';

  void set(String? workspaceId) => state = workspaceId;
}
