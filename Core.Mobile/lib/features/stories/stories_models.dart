import 'package:gymhive/infrastructure/api/social_api.dart';

class StoryViewersState {
  const StoryViewersState({
    required this.viewers,
    required this.nextCursor,
    this.isLoadingMore = false,
    this.loadMoreFailed = false,
  });

  final List<StoryViewerDto> viewers;
  final String? nextCursor;
  final bool isLoadingMore;
  final bool loadMoreFailed;

  StoryViewersState copyWith({
    bool isLoadingMore = false,
    bool loadMoreFailed = false,
  }) => StoryViewersState(
    viewers: viewers,
    nextCursor: nextCursor,
    isLoadingMore: isLoadingMore,
    loadMoreFailed: loadMoreFailed,
  );
}
