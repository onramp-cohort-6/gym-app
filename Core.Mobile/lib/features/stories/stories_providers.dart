import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';

/// The active stories of the gym, grouped by author.
final viewerStoriesProvider = FutureProvider.autoDispose<List<StoryGroupDto>>(
  (ref) {
    ref.watch(activeGymIdProvider);
    return ref.read(socialApiProvider).stories();
  },
  // The page has its own "Try again".
  retry: (_, _) => null,
);

/// The signed-in member's id, to tell their own stories apart.
final storyViewerIdProvider = FutureProvider.autoDispose<String>((ref) async {
  ref.watch(activeGymIdProvider);
  return (await ref.read(gymsApiProvider).profile()).userId;
}, retry: (_, _) => null);

/// Records that the member saw a story. A view that is not recorded must not
/// get in the way of the story, so a failure is ignored.
final recordStoryViewProvider = Provider<void Function(String)>(
  (ref) =>
      (storyId) =>
          ref.read(socialApiProvider).recordStoryView(storyId).ignore(),
);
