import 'dart:math';

import 'package:gymhive/features/check_in/check_in_models.dart';

/// Where the check-in feature gets its data. Widgets never use it directly:
/// they go through the providers in `check_in_providers.dart`.
///
/// Today only [SampleCheckInRepository] exists. The real one calls the API
/// through the generated client (#65) once it lands.
abstract interface class CheckInRepository {
  /// True while the data is sample data. The screens then show a banner.
  bool get usesSampleData;

  /// `GET /check-ins/status`.
  Future<CheckInStatus> getStatus();

  /// `POST /check-ins`. Send both coordinates, or neither when location
  /// access is denied: the server then refuses with
  /// [CheckInRefusal.locationDenied] and gives no points.
  ///
  /// [idempotencyKey] is the `Idempotency-Key` header. Reuse it when retrying
  /// the same scan, so a repeat never checks in twice.
  Future<CheckInOutcome> checkIn({
    required String qrToken,
    required double? latitude,
    required double? longitude,
    required String idempotencyKey,
  });
}

/// A new random UUID (version 4) for the `Idempotency-Key` header.
String newIdempotencyKey([Random? random]) {
  final rng = random ?? Random.secure();
  final bytes = List<int>.generate(16, (_) => rng.nextInt(256));
  bytes[6] = (bytes[6] & 0x0f) | 0x40;
  bytes[8] = (bytes[8] & 0x3f) | 0x80;
  final hex = bytes.map((b) => b.toRadixString(16).padLeft(2, '0')).join();
  return '${hex.substring(0, 8)}-${hex.substring(8, 12)}-'
      '${hex.substring(12, 16)}-${hex.substring(16, 20)}-${hex.substring(20)}';
}
