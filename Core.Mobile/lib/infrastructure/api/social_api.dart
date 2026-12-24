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
        LikeStateDto,
        MemberRef,
        PostDto,
        PostType,
        PostTypeKnown,
        PostTypeUnknown,
        PostTypeValue,
        StoryDto,
        StoryGroupDto;

/// Social feed (M7). Every method throws [ApiException] on failure.
///
/// Serves #99 (home feed and story row) and #102 (likes).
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
}

final socialApiProvider = Provider<SocialApi>(
  (ref) => SocialApi(ref.watch(gymApiProvider).m7SocialFeed),
);

/// When the post was made, as a UTC [DateTime].
extension PostDates on PostDto {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);
}
