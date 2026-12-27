import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/likes_provider.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';

/// The member's own user id, to offer "Report" on other members' reels only.
/// Null when it cannot be read.
final reelViewerIdProvider = FutureProvider.autoDispose<String?>((ref) async {
  ref.watch(activeGymIdProvider);
  try {
    return (await ref.watch(gymsApiProvider).profile()).userId;
  } on ApiException {
    return null;
  }
}, retry: (_, _) => null);

class ReelsState {
  const ReelsState(
    this.reels, {
    this.nextCursor,
    this.isDone = false,
    this.loadMoreFailed = false,
  });

  /// The tapped reel first. Empty when it cannot be shown.
  final List<PostDto> reels;

  final String? nextCursor;
  final bool isDone;
  final bool loadMoreFailed;
}

/// The reels of the viewer opened on one reel. A gym switch reads them again.
final reelsProvider = AsyncNotifierProvider.autoDispose
    .family<ReelsNotifier, ReelsState, String>(
      ReelsNotifier.new,
      retry: (_, _) => null,
    );

class ReelsNotifier extends AsyncNotifier<ReelsState> {
  ReelsNotifier(this.postId);

  final String postId;

  /// Goes up on every rebuild, so a late page for the old list is dropped.
  var _generation = 0;
  var _isLoadingMore = false;

  @override
  Future<ReelsState> build() async {
    _generation++;
    _isLoadingMore = false;
    ref.watch(activeGymIdProvider);
    final post = await ref.watch(socialApiProvider).post(postId);
    if (!_isShown(post)) return const ReelsState([], isDone: true);
    _recordLikes([post]);
    return ReelsState([post]);
  }

  static bool _isShown(PostDto post) =>
      post.type == PostType.reel && post.status == PostStatus.published;

  void _recordLikes(List<PostDto> reels) =>
      ref.read(likesProvider.notifier).record(LikeKind.post, [
        for (final r in reels)
          (id: r.id, liked: r.likedByMe, count: r.likeCount),
      ]);

  /// Adds the next page, without reels already in the list. After a failure
  /// only a call with [retry] asks again.
  Future<void> loadMore({bool retry = false}) async {
    final current = state.value;
    if (state.isLoading ||
        _isLoadingMore ||
        current == null ||
        current.isDone ||
        (current.loadMoreFailed && !retry)) {
      return;
    }
    final generation = _generation;
    _isLoadingMore = true;
    // Shows the spinner again after a failure.
    state = AsyncData(
      ReelsState(current.reels, nextCursor: current.nextCursor),
    );
    ReelsState next;
    try {
      final page = await ref
          .read(socialApiProvider)
          .reels(cursor: current.nextCursor);
      if (!ref.mounted || generation != _generation) return;
      final known = {postId, for (final r in current.reels) r.id};
      final added = [
        for (final r in page.items)
          if (_isShown(r) && known.add(r.id)) r,
      ];
      _recordLikes(added);
      next = ReelsState(
        [...current.reels, ...added],
        nextCursor: page.nextCursor,
        isDone: page.nextCursor == null,
      );
    } on ApiException {
      if (!ref.mounted || generation != _generation) return;
      next = ReelsState(
        current.reels,
        nextCursor: current.nextCursor,
        loadMoreFailed: true,
      );
    }
    _isLoadingMore = false;
    state = AsyncData(next);
  }
}
