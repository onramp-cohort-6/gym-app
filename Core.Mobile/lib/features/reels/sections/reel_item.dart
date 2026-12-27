import 'package:gymhive/features/reels/reels_player.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One reel: its video and what lies over it. Owns the player for as long as
/// the page is built.
class ReelItem extends StatefulWidget {
  const ReelItem({
    required this.reel,
    required this.createPlayer,
    required this.isVisible,
    required this.isShowing,
    required this.overlay,
    super.key,
  });

  final PostDto reel;
  final ReelPlayer Function(Uri url) createPlayer;

  /// This reel is the page on screen.
  final bool isVisible;

  /// The viewer itself is on screen: nothing covers it and the app is open.
  final bool isShowing;

  /// Lies over the video, in every state.
  final Widget overlay;

  @override
  State<ReelItem> createState() => _ReelItemState();
}

class _ReelItemState extends State<ReelItem> {
  ReelPlayer? _player;
  var _isReady = false;
  var _hasFailed = false;

  /// The member paused it with a tap.
  var _isPaused = false;

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void didUpdateWidget(ReelItem oldWidget) {
    super.didUpdateWidget(oldWidget);
    // Swiping back to a reel plays it again.
    if (!widget.isVisible) _isPaused = false;
    _apply();
  }

  @override
  void dispose() {
    _player?.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    final url = Uri.tryParse(widget.reel.mediaUrl ?? '');
    if (url == null || !url.isScheme('https')) {
      _hasFailed = true;
      return;
    }
    final player = widget.createPlayer(url);
    _player = player;
    try {
      await player.initialize();
    } on Object {
      if (mounted && _player == player) setState(() => _hasFailed = true);
      return;
    }
    if (!mounted || _player != player) return;
    setState(() => _isReady = true);
    _apply();
  }

  void _apply() {
    final player = _player;
    if (player == null || !_isReady) return;
    widget.isVisible && widget.isShowing && !_isPaused
        ? player.play()
        : player.pause();
  }

  void _retry() {
    _player?.dispose();
    setState(() {
      _isReady = false;
      _hasFailed = false;
    });
    _load();
  }

  void _togglePause() {
    setState(() => _isPaused = !_isPaused);
    _apply();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return Stack(
      fit: StackFit.expand,
      children: [
        const ColoredBox(color: AppColors.background),
        if (_hasFailed)
          AppStateView.error(message: l10n.reelsVideoFailed, onRetry: _retry)
        else if (!_isReady)
          const AppStateView.loading()
        else
          Semantics(
            button: true,
            label: _isPaused ? l10n.reelsPlay : l10n.reelsPause,
            onTap: _togglePause,
            excludeSemantics: true,
            child: GestureDetector(
              behavior: HitTestBehavior.opaque,
              onTap: _togglePause,
              child: Stack(
                alignment: Alignment.center,
                children: [
                  Center(
                    child: AspectRatio(
                      aspectRatio: 9 / 16,
                      child: _player!.view,
                    ),
                  ),
                  if (_isPaused)
                    const Icon(
                      Symbols.play_arrow,
                      fill: 1,
                      size: AppSizes.iconLg,
                      color: AppColors.onSurface,
                    ),
                ],
              ),
            ),
          ),
        widget.overlay,
      ],
    );
  }
}
