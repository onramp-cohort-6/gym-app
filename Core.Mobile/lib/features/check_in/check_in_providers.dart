import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/check_in_revision_provider.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/features/check_in/check_in_repository.dart';
import 'package:gymhive/features/check_in/check_in_sample_data.dart';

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

/// Sends check-ins. Its state is true while one is on its way.
final checkInControllerProvider = NotifierProvider<CheckInController, bool>(
  CheckInController.new,
);

class CheckInController extends Notifier<bool> {
  @override
  bool build() => false;

  /// Sends one of the sample scans. Sample data only.
  Future<CheckInOutcome?> submitSample(SampleScan scan) => submit(
    qrToken: scan.qrToken,
    latitude: scan.latitude,
    longitude: scan.longitude,
  );

  /// Sends one scan with a new `Idempotency-Key`, then reloads today's status.
  /// Null when there is no data source or a scan is already on its way.
  Future<CheckInOutcome?> submit({
    required String qrToken,
    required double? latitude,
    required double? longitude,
  }) async {
    final repository = ref.read(checkInRepositoryProvider);
    if (repository == null || state) return null;
    state = true;
    try {
      return await repository.checkIn(
        qrToken: qrToken,
        latitude: latitude,
        longitude: longitude,
        idempotencyKey: newIdempotencyKey(),
      );
    } finally {
      state = false;
      ref.invalidate(checkInStatusProvider);
      ref.read(checkInRevisionProvider.notifier).bump();
    }
  }
}
