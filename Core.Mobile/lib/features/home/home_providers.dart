import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/feed_revision_provider.dart';
import 'package:gymhive/app/likes_provider.dart';
import 'package:gymhive/features/home/home_models.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';

/// The posts and reels of the active gym, newest first.
final feedProvider = AsyncNotifierProvider.autoDispose<FeedNotifier, FeedState>(
  FeedNotifier.new,
  // The page has its own "Try again".
  retry: (_, _) => null,
);

class FeedNotifier extends AsyncNotifier<FeedState> {
  /// Goes up on every new first page, so a late "load more" of the old list
  /// is dropped.
  var _generation = 0;

  @override
  Future<FeedState> build() async {
    _generation++;
    ref.watch(activeGymIdProvider);
    // A post deleted from its detail page must leave the feed.
    ref.watch(feedRevisionProvider);
    final page = await ref.read(socialApiProvider).feed();
    _discardLikes(page.items);
    return FeedState(posts: page.items, nextCursor: page.nextCursor);
  }

  /// A post read again brings the server's like state, which wins over the
  /// like the member saved earlier in this session.
  void _discardLikes(List<PostDto> posts) => ref
      .read(likesProvider.notifier)
      .discardSettled(LikeKind.post, [for (final post in posts) post.id]);

  /// Adds the next page, without posts that are already in the list. After a
  /// failure only a call with [retry] asks again.
  Future<void> loadMore({bool retry = false}) async {
    final current = state.value;
    if (state.isLoading ||
        current == null ||
        current.nextCursor == null ||
        current.isLoadingMore ||
        (current.loadMoreFailed && !retry)) {
      return;
    }
    final generation = _generation;
    FeedState withCurrent({bool isLoading = false, bool failed = false}) =>
        FeedState(
          posts: current.posts,
          nextCursor: current.nextCursor,
          isLoadingMore: isLoading,
          loadMoreFailed: failed,
        );
    state = AsyncData(withCurrent(isLoading: true));
    try {
      final page = await ref
          .read(socialApiProvider)
          .feed(cursor: current.nextCursor);
      if (!ref.mounted || generation != _generation) return;
      _discardLikes(page.items);
      final known = {for (final post in current.posts) post.id};
      state = AsyncData(
        FeedState(
          posts: [
            ...current.posts,
            for (final post in page.items)
              if (known.add(post.id)) post,
          ],
          nextCursor: page.nextCursor,
        ),
      );
    } on ApiException {
      if (!ref.mounted || generation != _generation) return;
      state = AsyncData(withCurrent(failed: true));
    }
  }
}

/// The active stories of the gym, apart from the feed: when they cannot be
/// read, the feed still works.
final storiesProvider = FutureProvider.autoDispose<List<StoryGroupDto>>((ref) {
  ref.watch(activeGymIdProvider);
  return ref.read(socialApiProvider).stories();
}, retry: (_, _) => null);
