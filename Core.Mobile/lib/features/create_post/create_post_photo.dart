import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/foundation.dart';
import 'package:flutter/painting.dart';
import 'package:image/image.dart' as img;

/// The two shapes of a feed photo. The feed shows it uncropped, so the crop
/// happens here (`docs/gym/api-contract.md`, M7).
enum PhotoRatio {
  square(1080, 1080),
  portrait(1080, 1440);

  const PhotoRatio(this.width, this.height);

  final int width;
  final int height;

  Size get size => Size(width.toDouble(), height.toDouble());
}

/// The file to upload.
typedef PhotoFile = ({Uint8List bytes, int width, int height});

/// Reads a photo from the gallery, upright, and no larger than either ratio
/// needs: a full camera photo would take hundreds of megabytes of memory.
/// Throws when the file is not an image the phone can read.
Future<ui.Image> decodePhoto(Uint8List bytes) async {
  final codec = await ui.instantiateImageCodecWithSize(
    await ui.ImmutableBuffer.fromUint8List(bytes),
    getTargetSize: (width, height) {
      final scale = math.max(
        PhotoRatio.portrait.width / width,
        PhotoRatio.portrait.height / height,
      );
      if (scale >= 1) return const ui.TargetImageSize();
      return ui.TargetImageSize(
        width: (width * scale).ceil(),
        height: (height * scale).ceil(),
      );
    },
  );
  try {
    return (await codec.getNextFrame()).image;
  } finally {
    codec.dispose();
  }
}

/// Draws [photo] the way the preview shows it (cover, at [alignment]) and
/// writes it as JPEG. Only pixels are copied, so the location and other data
/// the camera put in the file never leave the phone.
Future<PhotoFile> cropPhoto(
  ui.Image photo,
  PhotoRatio ratio,
  Alignment alignment,
) async {
  final recorder = ui.PictureRecorder();
  paintImage(
    canvas: Canvas(recorder),
    rect: Offset.zero & ratio.size,
    image: photo,
    fit: BoxFit.cover,
    alignment: alignment,
    filterQuality: FilterQuality.medium,
  );
  final picture = recorder.endRecording();
  final cropped = await picture.toImage(ratio.width, ratio.height);
  picture.dispose();
  try {
    final pixels = await cropped.toByteData();
    final bytes = await compute(_encodeJpeg, (
      pixels: pixels!,
      width: ratio.width,
      height: ratio.height,
    ));
    return (bytes: bytes, width: ratio.width, height: ratio.height);
  } finally {
    cropped.dispose();
  }
}

Uint8List _encodeJpeg(({ByteData pixels, int width, int height}) photo) =>
    img.encodeJpg(
      img.Image.fromBytes(
        width: photo.width,
        height: photo.height,
        bytes: photo.pixels.buffer,
        numChannels: 4,
      ),
      quality: 85,
    );

/// Where the photo sits after the member dragged it by [delta] in a preview of
/// [box]. A photo that already fits in a direction does not move in it.
Alignment dragPhoto(Alignment from, Offset delta, Size photo, Size box) {
  final scale = math.max(box.width / photo.width, box.height / photo.height);
  double move(double at, double by, double hidden) =>
      hidden < 1 ? at : (at - 2 * by / hidden).clamp(-1, 1);
  return Alignment(
    move(from.x, delta.dx, photo.width * scale - box.width),
    move(from.y, delta.dy, photo.height * scale - box.height),
  );
}
