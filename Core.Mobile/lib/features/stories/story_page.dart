import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/stories/sections/story_view.dart';
import 'package:gymhive/features/stories/stories_providers.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

void _close(BuildContext context) =>
    context.canPop() ? context.pop() : context.go(AppRoutes.home);

/// The stories of one author, starting at [storyId]. Stories have no likes,
/// comments or view count.
class StoryPage extends ConsumerWidget {
  const StoryPage({required this.storyId, super.key});

  final String storyId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final stories = ref.watch(viewerStoriesProvider);
    final me = ref.watch(storyViewerIdProvider);

    Widget frame(Widget child) => Scaffold(
      appBar: AppBar(
        leading: AppIconButton(
          icon: Icons.close,
          label: l10n.storyClose,
          onPressed: () => _close(context),
        ),
      ),
      body: Center(child: child),
    );

    final error = stories.error ?? me.error;
    if (error != null) {
      return frame(
        AppStateView.error(
          message: apiErrorMessage(l10n, error),
          onRetry: () {
            ref.invalidate(viewerStoriesProvider);
            ref.invalidate(storyViewerIdProvider);
          },
        ),
      );
    }
    final groups = stories.value;
    final myId = me.value;
    if (groups == null || myId == null) {
      return frame(const AppStateView.loading());
    }
    for (final group in groups) {
      final index = group.stories.indexWhere((story) => story.id == storyId);
      if (index >= 0) {
        return _StoryPlayer(
          key: ValueKey(storyId),
          group: group,
          initialIndex: index,
          isMine: group.author.userId == myId,
        );
      }
    }
    return frame(
      AppStateView.empty(
        title: l10n.storyUnavailableTitle,
        message: l10n.storyUnavailableMessage,
      ),
    );
  }
}

/// Moves through the stories by itself. It waits while the member holds the
/// picture or has another page on top.
class _StoryPlayer extends ConsumerStatefulWidget {
  const _StoryPlayer({
    required this.group,
    required this.initialIndex,
    required this.isMine,
    super.key,
  });

  final StoryGroupDto group;
  final int initialIndex;
  final bool isMine;

  @override
  ConsumerState<_StoryPlayer> createState() => _StoryPlayerState();
}

class _StoryPlayerState extends ConsumerState<_StoryPlayer>
    with SingleTickerProviderStateMixin {
  static const _duration = Duration(seconds: 5);

  late final AnimationController _progress;
  final _viewed = <String>{};
  late int _index = widget.initialIndex;

  /// The picture is on screen, or there is none to wait for.
  bool _ready = false;
  bool _held = false;

  StoryDto get _story => widget.group.stories[_index];

  @override
  void initState() {
    super.initState();
    _progress = AnimationController(vsync: this, duration: _duration)
      ..addStatusListener((status) {
        if (status == AnimationStatus.completed) _next();
      });
    _show();
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _sync();
  }

  @override
  void dispose() {
    _progress.dispose();
    super.dispose();
  }

  /// Starts the current story and records that it was seen.
  void _show() {
    _ready = _story.mediaUrl == null;
    _progress.value = 0;
    if (!widget.isMine && _viewed.add(_story.id)) {
      ref.read(recordStoryViewProvider)(_story.id);
    }
  }

  /// Runs or stops the timer for the current state.
  void _sync() {
    if (!mounted) return;
    final canRun =
        _ready &&
        !_held &&
        (ModalRoute.of(context)?.isCurrent ?? true) &&
        // A screen reader user moves on when ready.
        !MediaQuery.accessibleNavigationOf(context);
    if (!canRun) {
      _progress.stop();
    } else if (!_progress.isAnimating) {
      _progress.forward();
    }
  }

  void _go(int index) {
    setState(() {
      _index = index;
      _show();
    });
    _sync();
  }

  void _next() {
    if (_index + 1 < widget.group.stories.length) {
      _go(_index + 1);
    } else if (ModalRoute.of(context)?.isCurrent ?? true) {
      _close(context);
    }
  }

  void _previous() => _go(_index > 0 ? _index - 1 : 0);

  void _onReady() {
    if (_ready || !mounted) return;
    _ready = true;
    _sync();
  }

  void _hold(bool held) {
    _held = held;
    _sync();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SafeArea(
        child: StoryView(
          author: widget.group.author,
          story: _story,
          index: _index,
          count: widget.group.stories.length,
          progress: _progress,
          onClose: () => _close(context),
          onPrevious: _previous,
          onNext: _next,
          onHold: _hold,
          onReady: _onReady,
          onReport: widget.isMine
              ? null
              : () => context.push(
                  AppRoutes.reportContent(type: 'story', targetId: _story.id),
                ),
        ),
      ),
    );
  }
}
