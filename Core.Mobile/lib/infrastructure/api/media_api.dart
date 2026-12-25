import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show MediaStatus, MediaStatusDto;

/// The HTTP client for presigned storage URLs. Not the API's Dio: that one adds the member's access token,
/// which must never go to the storage provider.
final storageDioProvider = Provider<Dio>((ref) {
  final dio = Dio(
    BaseOptions(
      connectTimeout: const Duration(seconds: 15),
      sendTimeout: const Duration(minutes: 2),
      receiveTimeout: const Duration(seconds: 30),
    ),
  );
  ref.onDispose(dio.close);
  return dio;
});

/// Media uploads (M7). Every method throws [ApiException] on failure.
///
/// The bytes go straight to storage, never through the API: [uploadJpeg], then [markUploaded], then [status]
/// until the media is `Ready`. While the server has no storage bucket, [uploadJpeg] is a 409
/// `Media.StorageNotConfigured`.
class MediaApi {
  MediaApi(this._client, this._storage);

  final M7SocialFeedClient _client;
  final Dio _storage;

  /// Asks for a presigned URL, sends the JPEG to it and returns the media id. [onProgress] gets 0 to 1.
  Future<String> uploadJpeg(
    Uint8List bytes, {
    required int width,
    required int height,
    void Function(double progress)? onProgress,
  }) => guard(() async {
    final upload = requirePayload(
      (await _client.mediaCreateUpload(
        body: CreateMediaUploadCommand(
          kind: MediaKind.image,
          mimeType: 'image/jpeg',
          sizeBytes: bytes.length,
          width: width,
          height: height,
        ),
      )).payload,
    );
    await _storage.put<void>(
      upload.uploadUrl,
      data: bytes,
      options: Options(
        headers: {
          ...upload.headers,
          // Storage refuses a chunked body, so the length is always given.
          Headers.contentLengthHeader: bytes.length,
        },
      ),
      onSendProgress: (sent, total) {
        if (total > 0) onProgress?.call(sent / total);
      },
    );
    return upload.id;
  });

  /// Tells the server the file is stored. It compares the file with what was declared: 409
  /// `Media.NotUploaded` or 422 `Media.Rejected`. Safe to repeat.
  Future<MediaStatusDto> markUploaded(String mediaId) => guard(
    () async =>
        requirePayload((await _client.mediaMarkUploaded(id: mediaId)).payload),
  );

  Future<MediaStatusDto> status(String mediaId) => guard(
    () async =>
        requirePayload((await _client.mediaGetStatus(id: mediaId)).payload),
  );
}

final mediaApiProvider = Provider<MediaApi>(
  (ref) => MediaApi(
    ref.watch(gymApiProvider).m7SocialFeed,
    ref.watch(storageDioProvider),
  ),
);
