import 'dart:io';
import 'dart:typed_data';
import 'dart:ui' as ui;

import 'package:flutter/painting.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/create_post/create_post_photo.dart';
import 'package:gymhive/infrastructure/api/media_api.dart';
import 'package:gymhive/infrastructure/api/posts_api.dart';
import 'package:image_picker/image_picker.dart';
import 'package:video_player/video_player.dart';

/// Opens the phone's photo picker; null when the member chose nothing. The
/// gallery only: content is not made with the camera in V1.
final photoPickerProvider = Provider<Future<Uint8List?> Function()>(
  (ref) => () async {
    final file = await ImagePicker().pickImage(
      source: ImageSource.gallery,
      requestFullMetadata: false,
    );
    return file?.readAsBytes();
  },
);

/// Opens the gallery for a video and reads how long it really is (the picker's
/// own length limit only applies to the camera); null when the member chose
/// nothing. Throws when the phone cannot read the file.
final videoLengthPickerProvider = Provider<Future<Duration?> Function()>(
  (ref) => () async {
    final file = await ImagePicker().pickVideo(source: ImageSource.gallery);
    if (file == null) return null;
    final video = VideoPlayerController.file(File(file.path));
    try {
      await video.initialize();
      return video.value.duration;
    } finally {
      await video.dispose();
    }
  },
);

/// The longest video a member may post.
const maxVideoLength = Duration(seconds: 60);

/// What the last chosen video got. Videos cannot be posted yet (#186, #239),
/// so only the length is checked and nothing is sent.
enum VideoNotice { tooLong, comingSoon, unreadable }

/// How often to ask whether the photo is ready, and how many times. After that
/// the page stops asking; the post still appears when the photo is ready.
final mediaPollProvider = Provider<({Duration every, int times})>(
  (ref) => (every: const Duration(seconds: 3), times: 40),
);

enum CreatePostStage {
  editing,
  uploading,

  /// The post is saved, but hidden until the server has processed the photo.
  processing,
  published,
  failed,
}

class CreatePostState {
  const CreatePostState({
    this.photo,
    this.ratio = PhotoRatio.portrait,
    this.alignment = Alignment.center,
    this.isPicking = false,
    this.isUnreadable = false,
    this.isCheckingVideo = false,
    this.videoNotice,
    this.stage = CreatePostStage.editing,
    this.progress = 0,
    this.isPosting = false,
    this.error,
  });

  final ui.Image? photo;
  final PhotoRatio ratio;

  /// Which part of the photo the crop keeps.
  final Alignment alignment;
  final bool isPicking;

  /// The last file chosen could not be opened as a photo.
  final bool isUnreadable;
  final bool isCheckingVideo;
  final VideoNotice? videoNotice;
  final CreatePostStage stage;

  /// Of the upload, 0 to 1.
  final double progress;

  /// `POST /posts` is in flight: it cannot be cancelled any more.
  final bool isPosting;

  /// Why [stage] is failed; null when the server could not process the photo.
  final Object? error;

  CreatePostState copyWith({
    PhotoRatio? ratio,
    Alignment? alignment,
    bool? isPicking,
    bool? isUnreadable,
    bool? isCheckingVideo,
    VideoNotice? videoNotice,
    bool clearVideoNotice = false,
    CreatePostStage? stage,
    double? progress,
    bool? isPosting,
    Object? error,
  }) => CreatePostState(
    photo: photo,
    ratio: ratio ?? this.ratio,
    alignment: alignment ?? this.alignment,
    isPicking: isPicking ?? this.isPicking,
    isUnreadable: isUnreadable ?? this.isUnreadable,
    isCheckingVideo: isCheckingVideo ?? this.isCheckingVideo,
    videoNotice: clearVideoNotice ? null : videoNotice ?? this.videoNotice,
    stage: stage ?? this.stage,
    progress: progress ?? this.progress,
    isPosting: isPosting ?? this.isPosting,
    error: error,
  );
}

/// The post being written. It lives in memory only while its pages are open:
/// there are no saved drafts. A gym switch starts over, so a photo chosen in
/// one gym is never posted in another.
final createPostProvider =
    NotifierProvider.autoDispose<CreatePostNotifier, CreatePostState>(
      CreatePostNotifier.new,
    );

class CreatePostNotifier extends Notifier<CreatePostState> {
  /// Changes when the work in progress no longer counts (cancelled, replaced,
  /// another gym), so its late answers are ignored.
  int _run = 0;

  /// The stored photo. Kept after a failure, so "Try again" neither uploads
  /// twice nor makes a second post: one photo belongs to one post.
  String? _mediaId;

  @override
  CreatePostState build() {
    ref.watch(activeGymIdProvider);
    _run++;
    _mediaId = null;
    ui.Image? shown;
    listenSelf((_, next) {
      if (identical(shown, next.photo)) return;
      shown?.dispose();
      shown = next.photo;
    });
    ref.onDispose(() => shown?.dispose());
    return const CreatePostState();
  }

  bool _isStale(int run) => !ref.mounted || run != _run;

  Future<void> pickPhoto() async {
    if (state.isPicking) return;
    final run = _run;
    state = state.copyWith(isPicking: true, isUnreadable: false);
    try {
      final bytes = await ref.read(photoPickerProvider)();
      if (_isStale(run)) return;
      if (bytes == null) {
        state = state.copyWith(isPicking: false);
        return;
      }
      final photo = await decodePhoto(bytes);
      if (_isStale(run)) {
        photo.dispose();
        return;
      }
      _mediaId = null;
      state = CreatePostState(photo: photo, ratio: state.ratio);
    } on Object {
      if (_isStale(run)) return;
      state = state.copyWith(isPicking: false, isUnreadable: true);
    }
  }

  Future<void> pickVideo() async {
    if (state.isCheckingVideo) return;
    final run = _run;
    state = state.copyWith(isCheckingVideo: true, clearVideoNotice: true);
    VideoNotice? notice;
    try {
      final length = await ref.read(videoLengthPickerProvider)();
      if (length != null) {
        notice = length > maxVideoLength
            ? VideoNotice.tooLong
            : VideoNotice.comingSoon;
      }
    } on Object {
      notice = VideoNotice.unreadable;
    }
    if (_isStale(run)) return;
    state = state.copyWith(isCheckingVideo: false, videoNotice: notice);
  }

  void removePhoto() {
    _mediaId = null;
    state = CreatePostState(ratio: state.ratio);
  }

  void setRatio(PhotoRatio ratio) {
    _mediaId = null;
    state = state.copyWith(ratio: ratio, alignment: Alignment.center);
  }

  void drag(Offset delta, Size box) {
    final photo = state.photo;
    if (photo == null) return;
    _mediaId = null;
    state = state.copyWith(
      alignment: dragPhoto(
        state.alignment,
        delta,
        Size(photo.width.toDouble(), photo.height.toDouble()),
        box,
      ),
    );
  }

  /// Back to the form, with the photo still chosen.
  void cancel() {
    _run++;
    state = state.copyWith(stage: CreatePostStage.editing);
  }

  /// Uploads the photo, creates the post, then waits until it can be shown.
  /// After a failure it continues from the step that failed.
  Future<void> publish(String caption) async {
    final photo = state.photo;
    if (photo == null || state.stage == CreatePostStage.uploading) return;
    final run = ++_run;
    final media = ref.read(mediaApiProvider);
    final posts = ref.read(postsApiProvider);
    state = state.copyWith(stage: CreatePostStage.uploading, progress: 0);
    try {
      if (_mediaId == null) {
        final file = await cropPhoto(photo, state.ratio, state.alignment);
        if (_isStale(run)) return;
        final id = await media.uploadJpeg(
          file.bytes,
          width: file.width,
          height: file.height,
          onProgress: (progress) {
            if (!_isStale(run)) state = state.copyWith(progress: progress);
          },
        );
        if (_isStale(run)) return;
        _mediaId = id;
      }
      final mediaId = _mediaId!;
      final stored = await media.markUploaded(mediaId);
      if (_isStale(run)) return;
      if (stored.status == MediaStatus.failed) return _photoFailed();
      final text = caption.trim();
      state = state.copyWith(isPosting: true);
      await posts.createPost(
        mediaId: mediaId,
        caption: text.isEmpty ? null : text,
      );
      if (_isStale(run)) return;
      state = state.copyWith(
        stage: CreatePostStage.processing,
        isPosting: false,
      );
      await _waitUntilReady(run, media, mediaId);
    } on Object catch (error) {
      if (_isStale(run)) return;
      if (error is ApiException && _needsNewUpload.contains(error.code)) {
        _mediaId = null;
      }
      state = state.copyWith(
        stage: CreatePostStage.failed,
        isPosting: false,
        error: error,
      );
    }
  }

  static const _needsNewUpload = {
    'Media.NotUploaded',
    'Media.Rejected',
    'Media.NotFound',
  };

  Future<void> _waitUntilReady(int run, MediaApi media, String id) async {
    final poll = ref.read(mediaPollProvider);
    for (var i = 0; i < poll.times; i++) {
      await Future<void>.delayed(poll.every);
      if (_isStale(run)) return;
      final MediaStatusDto answer;
      try {
        answer = await media.status(id);
      } on ApiException {
        // The post is already saved, so a missed answer is not a failure.
        continue;
      }
      if (_isStale(run)) return;
      if (answer.status == MediaStatus.ready) {
        state = state.copyWith(stage: CreatePostStage.published);
        return;
      }
      if (answer.status == MediaStatus.failed) return _photoFailed();
    }
  }

  void _photoFailed() {
    _mediaId = null;
    state = state.copyWith(stage: CreatePostStage.failed);
  }
}
