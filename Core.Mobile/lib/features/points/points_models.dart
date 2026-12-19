/// Models for `GET /me/points` in `docs/gym/api-contract.md` (M4 Points).
/// The server decides every number: the app only shows what it sends.
library;

/// A level. Levels are global and fixed by the platform.
class Level {
  const Level({
    required this.number,
    required this.name,
    required this.minLifetimePoints,
  });

  final int number;
  final String name;
  final int minLifetimePoints;
}

/// An extra weekly reward: reaching [visits] visits in a week adds [points].
/// In the original rules these are the 4th and 5th visit.
class WeekBonus {
  const WeekBonus({required this.visits, required this.points});

  final int visits;
  final int points;
}

/// A double-points window that is on right now.
class DoublePointsWindow {
  const DoublePointsWindow({
    required this.name,
    required this.endsAt,
    required this.multiplier,
  });

  final String name;

  /// UTC.
  final DateTime endsAt;
  final int multiplier;
}

/// The body of `GET /me/points`.
class MyPoints {
  const MyPoints({
    required this.balance,
    required this.lifetimePoints,
    required this.level,
    required this.nextLevel,
    required this.pointsToNextLevel,
    required this.streakWeeks,
    required this.bestStreakWeeks,
    required this.weekVisits,
    required this.weekTarget,
    required this.weekDays,
    required this.weekBonuses,
    required this.activeDoubleWindow,
  });

  /// Available points, the ones the shop accepts.
  final int balance;

  /// Every point ever earned. Levels follow this, not the balance.
  final int lifetimePoints;
  final Level level;

  /// Null at the top level.
  final Level? nextLevel;

  /// Null at the top level.
  final int? pointsToNextLevel;

  /// Qualifying weeks in a row.
  final int streakWeeks;

  /// The longest streak so far. Agreed on the #263 review; not yet in the
  /// contract, so the real data may come without it: null hides it.
  final int? bestStreakWeeks;
  final int weekVisits;

  /// Visits that make a qualifying week (3 in the original rules).
  final int weekTarget;

  /// The gym-local dates this week with an accepted check-in.
  final List<DateTime> weekDays;
  final List<WeekBonus> weekBonuses;
  final DoublePointsWindow? activeDoubleWindow;

  /// Monday to Sunday of the week that [weekDays] belongs to, or of [today]
  /// when there are no visits yet.
  List<({DateTime date, bool visited})> week(DateTime today) {
    final any = weekDays.isEmpty ? today : weekDays.first;
    final monday = any.day - any.weekday + 1;
    final visited = {
      for (final day in weekDays) DateTime(day.year, day.month, day.day),
    };
    return [
      for (var i = 0; i < 7; i++)
        if (DateTime(any.year, any.month, monday + i) case final date)
          (date: date, visited: visited.contains(date)),
    ];
  }

  /// How far [lifetimePoints] has come from this level to the next, 0 to 1.
  /// 1 at the top level.
  double get levelProgress {
    final next = nextLevel;
    if (next == null) return 1;
    final span = next.minLifetimePoints - level.minLifetimePoints;
    if (span <= 0) return 1;
    return ((lifetimePoints - level.minLifetimePoints) / span).clamp(0, 1);
  }
}
