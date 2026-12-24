import 'package:gymhive/infrastructure/api/social_api.dart';

/// The longest comment the API accepts (docs/gym/api-contract.md, M7).
const commentMaxLength = 500;

/// The replies of one comment that are shown.
class RepliesState {
  const RepliesState({
    this.replies = const [],
    this.nextCursor,
    this.isLoading = false,
    this.failed = false,
  });

  final List<CommentDto> replies;

  /// Null when every reply is loaded.
  final String? nextCursor;

  /// The first page or the next page is being read.
  final bool isLoading;

  /// The last read failed. Only "Try again" asks again.
  final bool failed;

  RepliesState copyWith({
    List<CommentDto>? replies,
    String? nextCursor,
    bool keepCursor = false,
    bool? isLoading,
    bool? failed,
  }) => RepliesState(
    replies: replies ?? this.replies,
    nextCursor: keepCursor ? this.nextCursor : nextCursor,
    isLoading: isLoading ?? this.isLoading,
    failed: failed ?? this.failed,
  );
}

/// The top-level comments loaded so far, and the replies the member opened.
class CommentsState {
  const CommentsState({
    required this.comments,
    this.nextCursor,
    this.isLoadingMore = false,
    this.loadMoreFailed = false,
    this.replies = const {},
  });

  final List<CommentDto> comments;

  /// Null when every comment is loaded.
  final String? nextCursor;
  final bool isLoadingMore;
  final bool loadMoreFailed;

  /// By comment id. A comment with an entry here is open.
  final Map<String, RepliesState> replies;

  CommentsState copyWith({
    List<CommentDto>? comments,
    String? nextCursor,
    bool keepCursor = true,
    bool? isLoadingMore,
    bool? loadMoreFailed,
    Map<String, RepliesState>? replies,
  }) => CommentsState(
    comments: comments ?? this.comments,
    nextCursor: keepCursor ? this.nextCursor : nextCursor,
    isLoadingMore: isLoadingMore ?? this.isLoadingMore,
    loadMoreFailed: loadMoreFailed ?? this.loadMoreFailed,
    replies: replies ?? this.replies,
  );
}

/// Whether a comment still has text to show.
bool isCommentVisible(CommentDto comment) =>
    comment.status == CommentStatus.published;

/// A post that members can still read.
bool isPostReadable(PostDto post) => post.status == PostStatus.published;
