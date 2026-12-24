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
/// Serves #99 (home feed and story row).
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
}

final socialApiProvider = Provider<SocialApi>(
  (ref) => SocialApi(ref.watch(gymApiProvider).m7SocialFeed),
);

/// When the post was made, as a UTC [DateTime].
extension PostDates on PostDto {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);
}
