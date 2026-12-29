import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/check_in_revision_provider.dart';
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
/// checks [checkInRepositoryProvider] first. Loads again after a gym switch;
/// the page also reads it again when the app or the tab comes back to the front.
final checkInStatusProvider = FutureProvider<CheckInStatus>((ref) {
  ref.watch(activeGymIdProvider);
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
  /// The last request that got no answer, with its `Idempotency-Key`. The
  /// server takes one key for one request only, so a retry reuses the key
  /// when it sends exactly the same code and location, and gets a new key
  /// when either changed. A check-in that did count then comes back as
  /// already checked in today, never as a second visit.
  _PendingCheckIn? _pending;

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
      final previous = _pending;
      final request =
          previous != null &&
              previous.qrToken == qrToken &&
              previous.latitude == latitude &&
              previous.longitude == longitude
          ? previous
          : _PendingCheckIn(qrToken, latitude, longitude, newIdempotencyKey());
      _pending = request;
      final outcome = await repository.checkIn(
        qrToken: request.qrToken,
        latitude: request.latitude,
        longitude: request.longitude,
        idempotencyKey: request.key,
      );
      _pending = null;
      return outcome;
    } finally {
      state = false;
      ref.invalidate(checkInStatusProvider);
      ref.read(checkInRevisionProvider.notifier).bump();
    }
  }
}

/// One check-in request and the key it was sent with.
class _PendingCheckIn {
  const _PendingCheckIn(this.qrToken, this.latitude, this.longitude, this.key);

  final String qrToken;
  final double? latitude;
  final double? longitude;
  final String key;
}
