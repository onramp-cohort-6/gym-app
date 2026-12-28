import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/stories/sections/story_reply_bar.dart';
import 'package:gymhive/features/stories/sections/story_view.dart';
import 'package:gymhive/features/stories/stories_providers.dart';
import 'package:gymhive/infrastructure/api/chat_api.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

void _close(BuildContext context) =>
    context.canPop() ? context.pop() : context.go(AppRoutes.home);

/// The stories of one author, starting at [storyId]. The owner can see who
/// viewed; stories have no likes or comments.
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
/// picture, writes a reply, or has another page or sheet on top.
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
  final _reply = TextEditingController();
  final _replyFocus = FocusNode();
  final _viewed = <String>{};
  late int _index = widget.initialIndex;

  /// The picture is on screen, or there is none to wait for.
  bool _ready = false;
  bool _held = false;
  bool _sending = false;

  StoryDto get _story => widget.group.stories[_index];

  @override
  void initState() {
    super.initState();
    _progress = AnimationController(vsync: this, duration: _duration)
      ..addStatusListener((status) {
        if (status == AnimationStatus.completed) _next();
      });
    _replyFocus.addListener(_sync);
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
    _reply.dispose();
    _replyFocus.dispose();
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
        !_replyFocus.hasFocus &&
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
      _reply.clear();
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

  Future<void> _send(String conversationId) async {
    final body = _reply.text.trim();
    if (body.isEmpty || _sending) return;
    final l10n = AppLocalizations.of(context);
    setState(() => _sending = true);
    try {
      await ref
          .read(chatApiProvider)
          .send(conversationId, body, replyToStoryId: _story.id);
      if (!mounted) return;
      _reply.clear();
      _replyFocus.unfocus();
      showAppSnackBar(context, l10n.storyReplySent, status: AppStatus.success);
    } on ApiException catch (error) {
      if (!mounted) return;
      showAppSnackBar(
        context,
        apiErrorMessage(l10n, error),
        status: AppStatus.error,
      );
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    // Not watching the chat also means the partnerships are never requested.
    final canReply = !widget.isMine && ref.watch(storyRepliesEnabledProvider);
    final chat = canReply
        ? ref.watch(storyReplyChatProvider(widget.group.author.userId)).value
        : null;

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
          isReplying: MediaQuery.viewInsetsOf(context).bottom > 0,
          footer: widget.isMine
              ? StoryViewersButton(
                  onPressed: () =>
                      context.push(AppRoutes.storyViewers(_story.id)),
                )
              : chat == null
              ? null
              : StoryReplyBar(
                  controller: _reply,
                  focusNode: _replyFocus,
                  isSending: _sending,
                  onSend: () => _send(chat),
                ),
        ),
      ),
    );
  }
}
