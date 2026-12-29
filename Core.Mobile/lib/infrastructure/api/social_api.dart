import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/paging.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/core/paging.dart' show CursorPage;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        CommentDto,
        CommentStatus,
        CommentStatusKnown,
        CommentStatusValue,
        LikeStateDto,
        MemberRef,
        PostDto,
        PostStatus,
        PostStatusKnown,
        PostStatusValue,
        PostType,
        PostTypeKnown,
        PostTypeUnknown,
        PostTypeValue,
        StoryDto,
        StoryGroupDto,
        StoryViewerDto;

/// Social feed (M7). Every method throws [ApiException] on failure.
///
/// Serves #99 (home feed and story row), #101 (post detail and comments), #102 (likes)
/// #106 (reels viewer) and #107 (story viewer).
class SocialApi {
  SocialApi(this._client);

  final M7SocialFeedClient _client;

  /// Posts and reels of the active gym, newest first.
  Future<CursorPage<PostDto>> feed({String? cursor, int? take}) =>
      guard(() async {
        final result = requirePayload(
          (await _client.feedGetFeed(cursor: cursor, take: take)).payload,
        );
        return CursorPage(items: result.items, nextCursor: result.nextCursor);
      });

  /// The reels of the active gym, newest first.
  Future<CursorPage<PostDto>> reels({String? cursor, int? take}) =>
      guard(() async {
        final result = requirePayload(
          (await _client.reelsGetReels(cursor: cursor, take: take)).payload,
        );
        return CursorPage(items: result.items, nextCursor: result.nextCursor);
      });

  /// One post or reel. 404 `Post.NotFound` when it does not exist, is hidden or belongs to another gym.
  Future<PostDto> post(String id) => guard(
    () async => requirePayload((await _client.postsGetPost(id: id)).payload),
  );

  /// Deletes the member's own post.
  Future<void> deletePost(String id) async {
    await guard(() => _client.postsDelete(id: id));
  }

  /// The top-level comments of a post.
  Future<CursorPage<CommentDto>> comments(
    String postId, {
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.postsGetComments(
        id: postId,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });

  /// The replies to one comment. Replies have no replies of their own.
  Future<CursorPage<CommentDto>> replies(
    String commentId, {
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.commentsGetReplies(
        id: commentId,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });

  /// Adds a comment, or a reply when [parentCommentId] is given. A reply to a reply is 422
  /// `Comment.ReplyTooDeep`.
  Future<CommentDto> addComment(
    String postId, {
    required String body,
    String? parentCommentId,
  }) => guard(
    () async => requirePayload(
      (await _client.postsAddComment(
        id: postId,
        body: CreateCommentRequest(
          body: body,
          parentCommentId: parentCommentId,
        ),
      )).payload,
    ),
  );

  /// Deletes the member's own comment.
  Future<void> deleteComment(String id) async {
    await guard(() => _client.commentsDelete(id: id));
  }

  /// Active stories grouped by author, unseen first.
  Future<List<StoryGroupDto>> stories() => guard(
    () async =>
        requirePayload((await _client.storiesGetStories()).payload).items,
  );

  /// Sets or clears the member's like on a post. Both calls can be repeated:
  /// the answer is the like state after the call. A story answers 409
  /// `Post.StoryNotLikeable`.
  Future<LikeStateDto> setPostLike(String id, {required bool liked}) =>
      guard(() async {
        final response = liked
            ? await _client.postsLike(id: id)
            : await _client.postsUnlike(id: id);
        return requirePayload(response.payload);
      });

  /// Sets or clears the member's like on a comment, like [setPostLike].
  Future<LikeStateDto> setCommentLike(String id, {required bool liked}) =>
      guard(() async {
        final response = liked
            ? await _client.commentsLike(id: id)
            : await _client.commentsUnlike(id: id);
        return requirePayload(response.payload);
      });

  /// Records that the member saw a story. Asking twice counts once, and the
  /// author's own views are not counted.
  Future<void> recordStoryView(String storyId) async {
    await guard(() => _client.storiesRecordView(id: storyId));
  }

  /// Who saw a story. Only its author may ask.
  Future<CursorPage<StoryViewerDto>> storyViewers(
    String storyId, {
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.storiesGetViewers(
        id: storyId,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });
}

final socialApiProvider = Provider<SocialApi>(
  (ref) => SocialApi(ref.watch(gymApiProvider).m7SocialFeed),
);

/// When the story was posted and when it goes away, as UTC [DateTime]s.
extension StoryDates on StoryDto {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);
  DateTime get expiresAtUtc => parseApiTimestamp(expiresAt);
}

/// When the member saw the story, as a UTC [DateTime].
extension StoryViewerDates on StoryViewerDto {
  DateTime get viewedAtUtc => parseApiTimestamp(viewedAt);
}

/// When the post was made, as a UTC [DateTime].
extension PostDates on PostDto {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);
}

/// When the comment was made, as a UTC [DateTime].
extension CommentDates on CommentDto {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);
}
