import 'package:gymhive/features/home/home_models.dart';
import 'package:gymhive/features/home/sections/post_card.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// [header], then the loaded posts. Asks for the next page near the end of the list; pulling
/// down starts again from the newest post.
class FeedList extends StatelessWidget {
  const FeedList({
    required this.header,
    required this.feed,
    required this.onOpen,
    required this.onNearEnd,
    required this.onRetryMore,
    required this.onRefresh,
    super.key,
  });

  final Widget header;
  final FeedState feed;
  final ValueChanged<PostDto> onOpen;
  final VoidCallback onNearEnd;
  final VoidCallback onRetryMore;
  final Future<void> Function() onRefresh;

  /// How far before the end the next page is asked for, in screen heights.
  static const _nearEnd = 1.5;

  /// A [depth] above 0 is a list inside this one, like the story row.
  bool _onMetrics(int depth, ScrollMetrics metrics) {
    if (depth > 0) return false;
    if (metrics.extentAfter < metrics.viewportDimension * _nearEnd) onNearEnd();
    return false;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return RefreshIndicator(
      onRefresh: onRefresh,
      // Sent when posts are added, so a short page loads the next one too.
      child: NotificationListener<ScrollMetricsNotification>(
        onNotification: (notification) =>
            _onMetrics(notification.depth, notification.metrics),
        child: NotificationListener<ScrollUpdateNotification>(
          onNotification: (notification) =>
              _onMetrics(notification.depth, notification.metrics),
          child: ListView.separated(
            physics: const AlwaysScrollableScrollPhysics(),
            padding: const EdgeInsetsDirectional.all(AppSpacing.page),
            itemCount: feed.posts.length + 2,
            separatorBuilder: (_, _) => const SizedBox(height: AppSpacing.lg),
            itemBuilder: (context, index) {
              if (index == 0) return header;
              if (index <= feed.posts.length) {
                final post = feed.posts[index - 1];
                return PostCard(
                  key: ValueKey(post.id),
                  post: post,
                  onTap: () => onOpen(post),
                );
              }
              if (feed.posts.isEmpty && feed.nextCursor == null) {
                return AppStateView.empty(
                  icon: Symbols.photo_library,
                  title: l10n.homeEmptyTitle,
                  message: l10n.homeEmptyMessage,
                );
              }
              if (feed.loadMoreFailed) {
                return AppStateView.error(
                  message: l10n.homeLoadMoreFailed,
                  onRetry: onRetryMore,
                  isCompact: true,
                );
              }
              return feed.isLoadingMore
                  ? const AppStateView.loading()
                  : const SizedBox.shrink();
            },
          ),
        ),
      ),
    );
  }
}
