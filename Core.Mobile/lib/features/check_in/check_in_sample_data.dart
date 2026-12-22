import 'dart:math';

import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/features/check_in/check_in_repository.dart';

/// The sample scans that can be sent with sample data, one per outcome.
enum SampleScan {
  atGym(SampleCheckInRepository.qrToken, SampleCheckInRepository.gymLatitude),

  /// About 1 km north of the sample gym.
  farAway(
    SampleCheckInRepository.qrToken,
    SampleCheckInRepository.gymLatitude + 0.01,
  ),
  wrongQr('not-the-gym-qr', SampleCheckInRepository.gymLatitude),
  noLocation(SampleCheckInRepository.qrToken, null);

  const SampleScan(this.qrToken, this.latitude);

  final String qrToken;
  final double? latitude;
  double? get longitude =>
      latitude == null ? null : SampleCheckInRepository.gymLongitude;
}

/// Sample check-in data shaped like the API, for debug builds only, until the
/// generated API client (#65) lands. It behaves like the server's rules so
/// every result screen can be reached:
///
/// - no location: [CheckInRefusal.locationDenied]
/// - any QR other than [qrToken]: [CheckInRefusal.qrInvalid]
/// - a second accepted check-in: [CheckInRefusal.alreadyToday]
/// - farther than [radiusMeters] from the sample gym: [CheckInRefusal.tooFar]
///
/// The numbers are made up. The screens mark them with a "Sample data" banner.
class SampleCheckInRepository implements CheckInRepository {
  SampleCheckInRepository({
    DateTime Function()? clock,
    this.latency = const Duration(milliseconds: 400),
  }) : _clock = clock ?? DateTime.now;

  /// The QR token that the sample gym accepts.
  static const qrToken = 'sample-gym-qr';
  static const gymLatitude = 33.8938;
  static const gymLongitude = 35.5018;
  static const radiusMeters = 150;

  final DateTime Function() _clock;
  final Duration latency;

  CheckInResult? _today;
  final Map<String, CheckInOutcome> _byKey = {};
  int _balance = 1200;

  @override
  bool get usesSampleData => true;

  @override
  Future<CheckInStatus> getStatus() async {
    await Future<void>.delayed(latency);
    return CheckInStatus(
      checkedInToday: _today != null,
      checkedInAt: _today?.checkedInAt,
      gymLatitude: gymLatitude,
      gymLongitude: gymLongitude,
      radiusMeters: radiusMeters,
    );
  }

  @override
  Future<CheckInOutcome> checkIn({
    required String qrToken,
    required double? latitude,
    required double? longitude,
    required String idempotencyKey,
  }) async {
    await Future<void>.delayed(latency);
    return _byKey[idempotencyKey] ??= _decide(qrToken, latitude, longitude);
  }

  CheckInOutcome _decide(String qr, double? latitude, double? longitude) {
    if (latitude == null || longitude == null) {
      return const CheckInRefused(CheckInRefusal.locationDenied);
    }
    if (qr != qrToken) return const CheckInRefused(CheckInRefusal.qrInvalid);
    if (_today != null) {
      return const CheckInRefused(CheckInRefusal.alreadyToday);
    }
    final distance = _distanceMeters(
      latitude,
      longitude,
      gymLatitude,
      gymLongitude,
    );
    if (distance > radiusMeters) {
      return const CheckInRefused(CheckInRefusal.tooFar);
    }

    const breakdown = [PointsLine(label: 'Gym check-in', points: 50)];
    _balance += 50;
    final now = _clock().toUtc();
    final result = CheckInResult(
      id: 'sample-${now.microsecondsSinceEpoch}',
      checkedInAt: now,
      localDate: DateTime(now.year, now.month, now.day),
      pointsEarned: 50,
      breakdown: breakdown,
      balance: _balance,
      weekVisits: 3,
      weekTarget: 3,
      streakWeeks: 4,
      newBadges: const [NewBadge(code: 'Regular', name: 'Regular')],
    );
    _today = result;
    return CheckInAccepted(result);
  }

  /// Great-circle distance. Only the sample needs it: the real server decides.
  static double _distanceMeters(
    double lat1,
    double lon1,
    double lat2,
    double lon2,
  ) {
    const earthRadius = 6371000.0;
    double rad(double degrees) => degrees * pi / 180;
    final dLat = rad(lat2 - lat1);
    final dLon = rad(lon2 - lon1);
    final a =
        pow(sin(dLat / 2), 2) +
        cos(rad(lat1)) * cos(rad(lat2)) * pow(sin(dLon / 2), 2);
    return 2 * earthRadius * asin(sqrt(a));
  }
}
