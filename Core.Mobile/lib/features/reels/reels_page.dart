import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/reels/reels_player.dart';
import 'package:gymhive/features/reels/reels_providers.dart';
import 'package:gymhive/features/reels/sections/reel_item.dart';
import 'package:gymhive/features/reels/sections/reel_overlay.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Full-screen reels, one per page, starting on the tapped one (design 15).
class ReelsPage extends ConsumerStatefulWidget {
  const ReelsPage({required this.postId, super.key});

  final String postId;

  @override
  ConsumerState<ReelsPage> createState() => _ReelsPageState();
}

class _ReelsPageState extends ConsumerState<ReelsPage> {
  final _pages = PageController();
  late final AppLifecycleListener _lifecycle;
  var _index = 0;
  var _isAppActive = true;

  @override
  void initState() {
    super.initState();
    _lifecycle = AppLifecycleListener(
      onStateChange: (state) =>
          setState(() => _isAppActive = state == AppLifecycleState.resumed),
    );
  }

  @override
  void dispose() {
    _lifecycle.dispose();
    _pages.dispose();
    super.dispose();
  }

  ReelsNotifier get _reels => ref.read(reelsProvider(widget.postId).notifier);

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final reels = ref.watch(reelsProvider(widget.postId));
    void retry() => ref.invalidate(reelsProvider(widget.postId));

    ref.listen(featureSwitchesProvider, (_, next) {
      if (!next.isEnabled(FeatureKeys.social)) context.go(AppRoutes.home);
    });

    final unavailable = AppStateView.empty(
      icon: Symbols.visibility_off,
      title: l10n.reelsUnavailableTitle,
    );
    final Widget? stateView = switch (reels) {
      AsyncData(:final value) when value.reels.isEmpty => unavailable,
      AsyncData() => null,
      AsyncError(:final error) when error is ApiException && error.isNotBuilt =>
        const AppStateView.comingSoon(),
      AsyncError(:final error)
          when error is ApiException && error.status == 404 =>
        unavailable,
      AsyncError(:final error)
          when error is ApiException && error.kind == ApiFailureKind.network =>
        AppStateView.offline(onRetry: retry),
      AsyncError() => AppStateView.error(onRetry: retry),
      _ => const AppStateView.loading(),
    };
    if (stateView != null) {
      // The next list starts from its first reel.
      _index = 0;
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenReels),
        body: stateView,
      );
    }
    final value = reels.requireValue;
    final ownUserId = ref.watch(reelViewerIdProvider);
    final isShowing = _isAppActive && (ModalRoute.isCurrentOf(context) ?? true);

    if (!value.isDone && _index >= value.reels.length - 2) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) _reels.loadMore();
      });
    }

    final pages = PageView.builder(
      controller: _pages,
      scrollDirection: Axis.vertical,
      // Keeps the reel before and after ready; players further away are
      // disposed with their pages.
      allowImplicitScrolling: true,
      // One more page for the spinner or the retry until the list ends.
      itemCount: value.reels.length + (value.isDone ? 0 : 1),
      onPageChanged: (index) => setState(() => _index = index),
      itemBuilder: (context, index) {
        if (index >= value.reels.length) {
          return value.loadMoreFailed
              ? AppStateView.error(
                  message: l10n.reelsLoadMoreFailed,
                  onRetry: () => _reels.loadMore(retry: true),
                )
              : const AppStateView.loading();
        }
        final reel = value.reels[index];
        return ReelItem(
          key: ValueKey(reel.id),
          reel: reel,
          createPlayer: ref.read(reelPlayerProvider),
          isVisible: index == _index,
          isShowing: isShowing,
          overlay: ReelOverlay(
            reel: reel,
            canReport:
                ownUserId.hasValue && ownUserId.value != reel.author.userId,
            onClose: () =>
                context.canPop() ? context.pop() : context.go(AppRoutes.home),
            onReport: () => context.push(
              AppRoutes.reportContent(type: 'reel', targetId: reel.id),
            ),
            onComments: () => context.push(AppRoutes.reelComments(reel.id)),
          ),
        );
      },
    );
    return Scaffold(body: pages);
  }
}
