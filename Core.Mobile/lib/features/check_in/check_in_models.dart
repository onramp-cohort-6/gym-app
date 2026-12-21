/// Models for the check-in routes in `docs/gym/api-contract.md` (M4 Check-in).
/// The server decides every number: the app only shows what it sends.
library;

/// `GET /check-ins/status`.
class CheckInStatus {
  const CheckInStatus({
    required this.checkedInToday,
    required this.checkedInAt,
    required this.gymLatitude,
    required this.gymLongitude,
    required this.radiusMeters,
  });

  final bool checkedInToday;

  /// UTC. Null when there is no accepted check-in today.
  final DateTime? checkedInAt;
  final double? gymLatitude;
  final double? gymLongitude;
  final int radiusMeters;
}

/// One line of the points breakdown, such as the standard check-in or a
/// double-points window. The label comes from the server.
class PointsLine {
  const PointsLine({required this.label, required this.points});

  final String label;
  final int points;
}

/// A badge awarded by this check-in.
class NewBadge {
  const NewBadge({required this.code, required this.name});

  /// One of the eight badge codes, such as `FirstStep` or `Regular`.
  final String code;
  final String name;
}

/// The body of an accepted `POST /check-ins`.
class CheckInResult {
  const CheckInResult({
    required this.id,
    required this.checkedInAt,
    required this.localDate,
    required this.pointsEarned,
    required this.breakdown,
    required this.balance,
    required this.weekVisits,
    required this.weekTarget,
    required this.streakWeeks,
    required this.newBadges,
  });

  final String id;

  /// UTC.
  final DateTime checkedInAt;

  /// The gym-local date of the visit.
  final DateTime localDate;
  final int pointsEarned;
  final List<PointsLine> breakdown;

  /// Available points after this check-in.
  final int balance;
  final int weekVisits;

  /// Visits that make a qualifying week (3 in the original rules).
  final int weekTarget;

  /// Qualifying weeks in a row.
  final int streakWeeks;
  final List<NewBadge> newBadges;
}

/// Why the server refused a check-in. No points are given for any of them.
enum CheckInRefusal {
  /// 422 `CheckIn.LocationDenied`: the scan came without a location.
  locationDenied('CheckIn.LocationDenied'),

  /// 422 `CheckIn.TooFar`: outside the gym's check-in radius.
  tooFar('CheckIn.TooFar'),

  /// 422 `CheckIn.QrInvalid`: not the gym's current QR code.
  qrInvalid('CheckIn.QrInvalid'),

  /// 409 `CheckIn.AlreadyToday`: one accepted check-in per gym-local day.
  alreadyToday('CheckIn.AlreadyToday');

  const CheckInRefusal(this.errorCode);

  /// The error code in the API response.
  final String errorCode;

  /// Null for any other code, which the app shows as a general error.
  static CheckInRefusal? fromErrorCode(String code) {
    for (final refusal in values) {
      if (refusal.errorCode == code) return refusal;
    }
    return null;
  }
}

/// What a check-in attempt ended with.
sealed class CheckInOutcome {
  const CheckInOutcome();
}

class CheckInAccepted extends CheckInOutcome {
  const CheckInAccepted(this.result);

  final CheckInResult result;
}

class CheckInRefused extends CheckInOutcome {
  const CheckInRefused(this.refusal);

  final CheckInRefusal refusal;
}
