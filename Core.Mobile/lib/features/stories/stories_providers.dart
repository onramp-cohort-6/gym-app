import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/stories/stories_models.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';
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

/// Whether a training partner can reply to a story. Off until V2: the server
/// refuses every story reply (#115). Build with `--dart-define=STORY_REPLIES=true`.
final storyRepliesEnabledProvider = Provider<bool>(
  (ref) => const bool.fromEnvironment('STORY_REPLIES'),
);

/// The direct chat with [userId] when they are a training partner now, else
/// null. Only partners can get a reply to a story.
final storyReplyChatProvider = FutureProvider.autoDispose
    .family<String?, String>((ref, userId) async {
      ref.watch(activeGymIdProvider);
      final partnerships = await ref.read(partnersApiProvider).partnerships();
      for (final partnership in partnerships) {
        if (partnership.partner.userId == userId &&
            partnership.endedAt == null) {
          return partnership.conversationId;
        }
      }
      return null;
    }, retry: (_, _) => null);

/// Who saw one of the member's own stories, a page at a time.
final storyViewersProvider = AsyncNotifierProvider.autoDispose
    .family<StoryViewersNotifier, StoryViewersState, String>(
      StoryViewersNotifier.new,
      retry: (_, _) => null,
    );

class StoryViewersNotifier extends AsyncNotifier<StoryViewersState> {
  StoryViewersNotifier(this.storyId);

  final String storyId;

  @override
  Future<StoryViewersState> build() async {
    ref.watch(activeGymIdProvider);
    final page = await ref.read(socialApiProvider).storyViewers(storyId);
    return StoryViewersState(viewers: page.items, nextCursor: page.nextCursor);
  }

  Future<void> loadMore() async {
    final current = state.value;
    if (current == null ||
        current.nextCursor == null ||
        current.isLoadingMore) {
      return;
    }
    state = AsyncData(current.copyWith(isLoadingMore: true));
    try {
      final page = await ref
          .read(socialApiProvider)
          .storyViewers(storyId, cursor: current.nextCursor);
      if (!ref.mounted) return;
      state = AsyncData(
        StoryViewersState(
          viewers: [...current.viewers, ...page.items],
          nextCursor: page.nextCursor,
        ),
      );
    } on ApiException {
      if (!ref.mounted) return;
      state = AsyncData(current.copyWith(loadMoreFailed: true));
    }
  }
}
