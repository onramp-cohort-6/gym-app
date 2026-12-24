import 'package:gymhive/infrastructure/api/social_api.dart';

/// The posts loaded so far and where the next page starts.
class FeedState {
  const FeedState({
    required this.posts,
    this.nextCursor,
    this.isLoadingMore = false,
    this.loadMoreFailed = false,
  });

  final List<PostDto> posts;

  /// Null when every post is loaded.
  final String? nextCursor;
  final bool isLoadingMore;

  /// The next page could not be read. Only "Try again" asks for it again.
  final bool loadMoreFailed;
}

/// The shape (width / height) that is kept free for a post's image: its own
/// shape, between 3:4 and 1.91:1, or a square when the size is not known.
double postAspectRatio(int? width, int? height) {
  if (width == null || height == null || width <= 0 || height <= 0) return 1;
  return (width / height).clamp(3 / 4, 1.91);
}

/// The story a tap on the author opens: the first unseen one, or the first
/// when all are seen. Null when the author has none.
StoryDto? storyToOpen(StoryGroupDto group) =>
    group.stories.where((story) => !story.seen).firstOrNull ??
    group.stories.firstOrNull;
