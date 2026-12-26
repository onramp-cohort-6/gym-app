import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/feed_revision_provider.dart';
import 'package:gymhive/app/likes_provider.dart';
import 'package:gymhive/features/post_detail/post_detail_models.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';

/// One post. A gym switch reads it again.
final postProvider = FutureProvider.autoDispose.family<PostDto, String>((
  ref,
  id,
) async {
  ref.watch(activeGymIdProvider);
  final post = await ref.watch(socialApiProvider).post(id);
  ref.read(likesProvider.notifier).record(LikeKind.post, [
    (id: post.id, liked: post.likedByMe, count: post.likeCount),
  ]);
  return post;
}, retry: (_, _) => null);

/// The member's own user id, to know which posts and comments are theirs.
/// Null when it cannot be read: nothing then offers "Delete".
final ownUserIdProvider = FutureProvider.autoDispose<String?>((ref) async {
  ref.watch(activeGymIdProvider);
  try {
    return (await ref.watch(gymsApiProvider).profile()).userId;
  } on ApiException {
    return null;
  }
}, retry: (_, _) => null);

/// The comments of one post, page by page, with the replies the member opened.
final commentsProvider = AsyncNotifierProvider.autoDispose
    .family<CommentsNotifier, CommentsState, String>(
      CommentsNotifier.new,
      retry: (_, _) => null,
    );

class CommentsNotifier extends AsyncNotifier<CommentsState> {
  CommentsNotifier(this.postId);

  final String postId;

  /// Goes up on every new first page, so a late answer for the old list is
  /// dropped.
  var _generation = 0;

  @override
  Future<CommentsState> build() async {
    _generation++;
    ref.watch(activeGymIdProvider);
    final page = await ref.read(socialApiProvider).comments(postId);
    _recordLikes(page.items);
    return CommentsState(comments: page.items, nextCursor: page.nextCursor);
  }

  /// Comments read bring the server's like state into the shared likes.
  void _recordLikes(List<CommentDto> comments) =>
      ref.read(likesProvider.notifier).record(LikeKind.comment, [
        for (final c in comments)
          (id: c.id, liked: c.likedByMe, count: c.likeCount),
      ]);

  /// Adds the next page, without comments already in the list. After a failure
  /// only a call with [retry] asks again.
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
    state = AsyncData(
      current.copyWith(isLoadingMore: true, loadMoreFailed: false),
    );
    try {
      final page = await ref
          .read(socialApiProvider)
          .comments(postId, cursor: current.nextCursor);
      if (!ref.mounted || generation != _generation) return;
      _recordLikes(page.items);
      final latest = state.value ?? current;
      final known = {for (final c in latest.comments) c.id};
      state = AsyncData(
        latest.copyWith(
          comments: [
            ...latest.comments,
            for (final c in page.items)
              if (known.add(c.id)) c,
          ],
          nextCursor: page.nextCursor,
          keepCursor: false,
          isLoadingMore: false,
        ),
      );
    } on ApiException {
      if (!ref.mounted || generation != _generation) return;
      state = AsyncData(
        (state.value ?? current).copyWith(
          isLoadingMore: false,
          loadMoreFailed: true,
        ),
      );
    }
  }

  /// Opens the replies of a comment, or closes them when they are open.
  Future<void> toggleReplies(String commentId) async {
    final current = state.value;
    if (current == null) return;
    if (current.replies.containsKey(commentId)) {
      state = AsyncData(
        current.copyWith(replies: {...current.replies}..remove(commentId)),
      );
      return;
    }
    await _loadReplies(commentId, first: true);
  }

  /// Reads the next page of the replies, or the first after a failure.
  Future<void> loadMoreReplies(String commentId) async {
    final replies = state.value?.replies[commentId];
    if (replies == null || replies.isLoading) return;
    await _loadReplies(commentId, first: replies.nextCursor == null);
  }

  Future<void> _loadReplies(String commentId, {required bool first}) async {
    final generation = _generation;
    // [mustExist]: after an await, do nothing when the member closed the
    // replies meanwhile, so they do not open again by themselves.
    void put(
      RepliesState Function(RepliesState) change, {
      bool mustExist = false,
    }) {
      final current = state.value;
      if (current == null) return;
      if (mustExist && !current.replies.containsKey(commentId)) return;
      final before = current.replies[commentId] ?? const RepliesState();
      state = AsyncData(
        current.copyWith(
          replies: {...current.replies, commentId: change(before)},
        ),
      );
    }

    final cursor = first ? null : state.value?.replies[commentId]?.nextCursor;
    put((r) => r.copyWith(isLoading: true, failed: false, keepCursor: true));
    try {
      final page = await ref
          .read(socialApiProvider)
          .replies(commentId, cursor: cursor);
      if (!ref.mounted || generation != _generation) return;
      _recordLikes(page.items);
      put((r) {
        final known = {
          for (final c in first ? <CommentDto>[] : r.replies) c.id,
        };
        return RepliesState(
          replies: [
            ...(first ? const <CommentDto>[] : r.replies),
            for (final c in page.items)
              if (known.add(c.id)) c,
          ],
          nextCursor: page.nextCursor,
        );
      }, mustExist: true);
    } on ApiException {
      if (!ref.mounted || generation != _generation) return;
      put(
        (r) => r.copyWith(isLoading: false, failed: true, keepCursor: true),
        mustExist: true,
      );
    }
  }

  /// Sends a comment, or a reply to [parentId]. Answers the failure, or null.
  Future<ApiException?> send(String body, {String? parentId}) async {
    // Everything the rest of the method needs is read before the first await:
    // the member may leave the page while the request runs.
    final api = ref.read(socialApiProvider);
    try {
      await api.addComment(postId, body: body, parentCommentId: parentId);
    } on ApiException catch (error) {
      return error;
    }
    if (!ref.mounted) return null;
    await _refreshAfterChange(
      api,
      openParent: parentId,
      topLevelDelta: parentId == null ? 1 : 0,
    );
    return null;
  }

  /// Deletes the member's own comment. Answers the failure, or null.
  Future<ApiException?> delete(String commentId) async {
    final api = ref.read(socialApiProvider);
    final isTopLevel =
        state.value?.comments.any((c) => c.id == commentId) ?? false;
    try {
      await api.deleteComment(commentId);
    } on ApiException catch (error) {
      return error;
    }
    if (!ref.mounted) return null;
    await _refreshAfterChange(api, topLevelDelta: isTopLevel ? -1 : 0);
    return null;
  }

  /// Reads pages with [read] until at least [wanted] items are loaded or there
  /// are no more, so a list the member had scrolled keeps its length.
  Future<CursorPage<CommentDto>> _readUpTo(
    Future<CursorPage<CommentDto>> Function(String? cursor) read,
    int wanted,
  ) async {
    var page = await read(null);
    final items = [...page.items];
    var next = page.nextCursor;
    while (next != null && items.length < wanted) {
      page = await read(next);
      final known = {for (final c in items) c.id};
      items.addAll(page.items.where((c) => known.add(c.id)));
      next = page.nextCursor;
    }
    return CursorPage(items: items, nextCursor: next);
  }

  /// Reads the loaded comments again, as many pages as the member had, and the
  /// replies that were open, so the lists and the counts match the server.
  /// [openParent] is the comment a reply was just sent to: its replies open.
  /// A failure here keeps what is shown, and so does leaving the page.
  Future<void> _refreshAfterChange(
    SocialApi api, {
    String? openParent,
    int topLevelDelta = 0,
  }) async {
    final current = state.value;
    if (current == null) return;
    final open = {...current.replies.keys, ?openParent};
    final generation = _generation;
    try {
      final page = await _readUpTo(
        (cursor) => api.comments(postId, cursor: cursor),
        current.comments.length + topLevelDelta,
      );
      final replies = <String, RepliesState>{};
      for (final id in open) {
        final parent = page.items.where((c) => c.id == id).firstOrNull;
        if (parent == null) continue;
        final before = current.replies[id]?.replies.length ?? 0;
        final wanted =
            (before > parent.replyCount ? before : parent.replyCount) +
            (id == openParent ? 1 : 0);
        final result = await _readUpTo(
          (cursor) => api.replies(id, cursor: cursor),
          wanted,
        );
        replies[id] = RepliesState(
          replies: result.items,
          nextCursor: result.nextCursor,
        );
      }
      // Only a finished reload replaces the lists and drops older reads; a
      // failed one leaves a "load more" that is running to finish normally.
      if (!ref.mounted || generation != _generation) return;
      _generation++;
      // The reload is accepted: its likes are what the server says now.
      _recordLikes([
        ...page.items,
        for (final r in replies.values) ...r.replies,
      ]);
      state = AsyncData(
        CommentsState(
          comments: page.items,
          nextCursor: page.nextCursor,
          replies: replies,
        ),
      );
      ref.invalidate(postProvider(postId));
    } on ApiException {
      // Keep the lists as they are; pulling down reads them again.
    }
  }

  /// Reads everything again (pull to refresh).
  Future<void> refresh() async {
    ref.invalidateSelf();
    ref.invalidate(postProvider(postId));
    try {
      await future;
    } on ApiException {
      // The page shows the error with its own "Try again".
    }
  }

  /// Deletes the post and tells the feed. Answers the failure, or null.
  Future<ApiException?> deletePost() async {
    // Read before the await: the member may go back while the request runs,
    // and the feed must lose the post either way.
    final api = ref.read(socialApiProvider);
    final feed = ref.read(feedRevisionProvider.notifier);
    try {
      await api.deletePost(postId);
    } on ApiException catch (error) {
      return error;
    }
    feed.bump();
    return null;
  }
}
