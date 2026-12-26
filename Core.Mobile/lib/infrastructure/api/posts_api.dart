import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

/// Publishing posts (M7, `POST /posts`). Throws [ApiException] on failure.
class PostsApi {
  PostsApi(this._client);

  final M7SocialFeedClient _client;

  /// Creates a post with one image. The server keeps it `Pending`, out of the feed, until the media is `Ready`.
  Future<void> createPost({required String mediaId, String? caption}) =>
      guard(() async {
        await _client.postsCreate(
          body: CreatePostRequest(
            type: PostType.post,
            caption: caption,
            mediaAssetId: mediaId,
          ),
        );
      });
}

final postsApiProvider = Provider<PostsApi>(
  (ref) => PostsApi(ref.watch(gymApiProvider).m7SocialFeed),
);
