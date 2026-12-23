/// Models for `GET /me/badges` in `docs/gym/api-contract.md` (M4 Badges).
/// The eight badges are global; the server decides who earned what.
library;

/// One of the eight badges, earned or locked.
class GymBadge {
  const GymBadge({
    required this.code,
    required this.name,
    required this.description,
    required this.iconKey,
    required this.isEarned,
    required this.awardedAt,
    required this.progressCurrent,
    required this.progressTarget,
  });

  /// `FirstStep`, `Regular`, `IronHabit`, `Comeback`, `TrainingBuddy`,
  /// `Recruiter`, `Challenger` or `Podium`.
  final String code;
  final String name;
  final String description;
  final String iconKey;
  final bool isEarned;

  /// UTC. Null while locked.
  final DateTime? awardedAt;
  final int progressCurrent;
  final int progressTarget;

  /// 0 to 1. Full once earned.
  double get progress {
    if (isEarned) return 1;
    if (progressTarget <= 0) return 0;
    return (progressCurrent / progressTarget).clamp(0, 1);
  }
}

/// The body of `GET /me/badges`.
class MyBadges {
  const MyBadges({required this.earnedCount, required this.items});

  final int earnedCount;

  /// All eight, earned or not.
  final List<GymBadge> items;
}
