import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/feed_revision_provider.dart';
import 'package:gymhive/features/post_detail/post_detail_models.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';

/// One post. A gym switch reads it again.
final postProvider = FutureProvider.autoDispose.family<PostDto, String>((
  ref,
  id,
) {
  ref.watch(activeGymIdProvider);
  return ref.watch(socialApiProvider).post(id);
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
    return CommentsState(comments: page.items, nextCursor: page.nextCursor);
  }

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
    void put(RepliesState Function(RepliesState) change) {
      final current = state.value;
      if (current == null) return;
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
      });
    } on ApiException {
      if (!ref.mounted || generation != _generation) return;
      put((r) => r.copyWith(isLoading: false, failed: true, keepCursor: true));
    }
  }

  /// Sends a comment, or a reply to [parentId]. Answers the failure, or null.
  Future<ApiException?> send(String body, {String? parentId}) async {
    try {
      await ref
          .read(socialApiProvider)
          .addComment(postId, body: body, parentCommentId: parentId);
    } on ApiException catch (error) {
      return error;
    }
    await _refreshAfterChange(openParent: parentId);
    return null;
  }

  /// Deletes the member's own comment. Answers the failure, or null.
  Future<ApiException?> delete(String commentId) async {
    try {
      await ref.read(socialApiProvider).deleteComment(commentId);
    } on ApiException catch (error) {
      return error;
    }
    await _refreshAfterChange();
    return null;
  }

  /// Reads the first page again, and the replies that were open, so the lists
  /// and the counts match the server. A failure here keeps what is shown.
  Future<void> _refreshAfterChange({String? openParent}) async {
    final current = state.value;
    if (current == null) return;
    final open = {...current.replies.keys, ?openParent};
    final generation = ++_generation;
    try {
      final api = ref.read(socialApiProvider);
      final page = await api.comments(postId);
      final replies = <String, RepliesState>{};
      for (final id in open) {
        if (!page.items.any((c) => c.id == id)) continue;
        final result = await api.replies(id);
        replies[id] = RepliesState(
          replies: result.items,
          nextCursor: result.nextCursor,
        );
      }
      if (!ref.mounted || generation != _generation) return;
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
    try {
      await ref.read(socialApiProvider).deletePost(postId);
    } on ApiException catch (error) {
      return error;
    }
    ref.read(feedRevisionProvider.notifier).bump();
    return null;
  }
}
