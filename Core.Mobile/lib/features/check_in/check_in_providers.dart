import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/check_in/check_in_location.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/features/check_in/check_in_repository.dart';
import 'package:gymhive/features/check_in/check_in_sample_data.dart';
import 'package:gymhive/features/check_in/sections/qr_scanner.dart';

/// The check-in data source. Sample data in debug builds; null in release
/// builds until the real API client (#65) lands, so the tab shows a
/// coming-soon state there and makes no request.
final checkInRepositoryProvider = Provider<CheckInRepository?>(
  (ref) => kDebugMode ? SampleCheckInRepository() : null,
);

/// Today's check-in state. Throws when there is no data source; the page
/// checks [checkInRepositoryProvider] first.
final checkInStatusProvider = FutureProvider<CheckInStatus>((ref) {
  final repository = ref.watch(checkInRepositoryProvider);
  if (repository == null) throw StateError('No check-in data source.');
  return repository.getStatus();
});

/// The phone's location. Tests replace it.
final locationSourceProvider = Provider<LocationSource>(
  (ref) => const DeviceLocationSource(),
);

/// The camera preview that reads QR codes. Tests replace it.
final qrCameraProvider = Provider<QrCameraBuilder>(
  (ref) =>
      ({required onCode, required onOpenSettings}) =>
          DeviceQrCamera(onCode: onCode, onOpenSettings: onOpenSettings),
);

/// The phone found no position in time, so nothing was sent.
class LocationNotFoundException implements Exception {
  const LocationNotFoundException();
}

/// Sends check-ins. Its state is true while one is on its way.
final checkInControllerProvider = NotifierProvider<CheckInController, bool>(
  CheckInController.new,
);

class CheckInController extends Notifier<bool> {
  /// The `Idempotency-Key` of a scan that has no answer yet. A retry after a
  /// lost connection reuses it, so it can never count twice.
  String? _pendingKey;

  @override
  bool build() => false;

  /// Reads the location, then sends the scanned [qrToken]. Without location
  /// access it sends no coordinates, and the server refuses it.
  ///
  /// Throws [LocationNotFoundException] when there is no position in time.
  Future<CheckInOutcome?> submitScan(String qrToken) => _send(() async {
    return switch (await ref.read(locationSourceProvider).locate()) {
      LocationFound(:final latitude, :final longitude) => (
        qrToken,
        latitude,
        longitude,
      ),
      LocationDenied() => (qrToken, null, null),
      LocationNotFound() => throw const LocationNotFoundException(),
    };
  });

  /// Sends one of the sample scans. Sample data only.
  Future<CheckInOutcome?> submitSample(SampleScan scan) =>
      _send(() async => (scan.qrToken, scan.latitude, scan.longitude));

  /// Null when there is no data source or a scan is already on its way.
  /// Reloads today's status afterwards.
  Future<CheckInOutcome?> _send(
    Future<(String, double?, double?)> Function() read,
  ) async {
    final repository = ref.read(checkInRepositoryProvider);
    if (repository == null || state) return null;
    state = true;
    try {
      final (qrToken, latitude, longitude) = await read();
      final outcome = await repository.checkIn(
        qrToken: qrToken,
        latitude: latitude,
        longitude: longitude,
        idempotencyKey: _pendingKey ??= newIdempotencyKey(),
      );
      _pendingKey = null;
      return outcome;
    } finally {
      state = false;
      ref.invalidate(checkInStatusProvider);
    }
  }
}
