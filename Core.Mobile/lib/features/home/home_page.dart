import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/home/home_providers.dart';
import 'package:gymhive/features/home/sections/create_post_card.dart';
import 'package:gymhive/features/home/sections/feed_list.dart';
import 'package:gymhive/features/home/sections/story_row.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The Home tab: what is new in the member's gym (design 01).
class HomePage extends ConsumerWidget {
  const HomePage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    void retry() => ref.invalidate(feedProvider);

    // Watched here, so the switches are already read when the create page opens.
    final canPost = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.social);

    // Only other members' stories: none while they load or when they fail.
    final groups = switch (ref.watch(storiesProvider)) {
      AsyncData(:final value) => value,
      _ => const <StoryGroupDto>[],
    };
    final header = Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        StoryRow(
          groups: groups,
          onAdd: null, // Hidden until stories can be posted (#648).
          onOpen: (story) => context.push(AppRoutes.story(story.id)),
        ),
        if (canPost) ...[
          if (groups.isNotEmpty) const SizedBox(height: AppSpacing.md),
          CreatePostCard(onCreate: () => context.push(AppRoutes.createContent)),
        ],
      ],
    );

    Future<void> refresh() async {
      ref.invalidate(storiesProvider);
      ref.invalidate(feedProvider);
      try {
        await ref.read(feedProvider.future);
      } on ApiException {
        // The page shows the error with its own "Try again".
      }
    }

    return Scaffold(
      appBar: AppTopBar(
        title: l10n.navHome,
        actions: [
          AppIconButton(
            icon: Symbols.notifications,
            label: l10n.notifications,
            onPressed: () => context.go(AppRoutes.notifications),
          ),
        ],
      ),
      // A gym switch gives AsyncLoading, never the posts of the gym left.
      body: switch (ref.watch(feedProvider)) {
        AsyncData(:final value) => FeedList(
          header: header,
          feed: value,
          onOpen: (post) => post.type == PostType.reel
              ? context.push(AppRoutes.reel(post.id))
              : context.go(AppRoutes.post(post.id)),
          onNearEnd: () => ref.read(feedProvider.notifier).loadMore(),
          onRetryMore: () =>
              ref.read(feedProvider.notifier).loadMore(retry: true),
          onRefresh: refresh,
        ),
        AsyncError(:final error)
            when error is ApiException && error.isNotBuilt =>
          const AppStateView.comingSoon(),
        AsyncError(:final error)
            when error is ApiException &&
                error.kind == ApiFailureKind.network =>
          AppStateView.offline(onRetry: retry),
        AsyncError(:final error)
            when error is ApiException && error.status == 403 =>
          const AppStateView.permissionDenied(),
        AsyncError() => AppStateView.error(onRetry: retry),
        _ => ListView(
          physics: const NeverScrollableScrollPhysics(),
          padding: const EdgeInsetsDirectional.all(AppSpacing.page),
          children: [
            header,
            const SizedBox(height: AppSpacing.lg),
            const AppSkeletonCard(),
            const SizedBox(height: AppSpacing.lg),
            const AppSkeletonCard(),
          ],
        ),
      },
    );
  }
}
