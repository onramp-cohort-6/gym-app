import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:video_player/video_player.dart';

final reelPlayerProvider = Provider<ReelPlayer Function(Uri url)>(
  (ref) => ReelPlayer.new,
);

/// The video of one reel. Widget tests fake it.
class ReelPlayer {
  ReelPlayer(Uri url) : _video = VideoPlayerController.networkUrl(url);

  final VideoPlayerController _video;

  /// Loads the video, set to loop. Throws when it cannot be played.
  Future<void> initialize() async {
    await _video.initialize();
    await _video.setLooping(true);
  }

  Future<void> play() => _video.play();
  Future<void> pause() => _video.pause();

  /// The picture, filling the space it is given.
  Widget get view => FittedBox(
    fit: BoxFit.cover,
    clipBehavior: Clip.hardEdge,
    child: SizedBox.fromSize(
      size: _video.value.size,
      child: VideoPlayer(_video),
    ),
  );

  void dispose() => _video.dispose();
}
