import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/points_repository.dart';

/// Sample points data shaped like the API, for debug builds only, until the
/// generated API client (#65) lands. The numbers and level names are made up;
/// the screens mark them with a "Sample data" banner.
class SamplePointsRepository implements PointsRepository {
  SamplePointsRepository({
    DateTime Function()? clock,
    this.latency = const Duration(milliseconds: 400),
  }) : _clock = clock ?? DateTime.now;

  final DateTime Function() _clock;
  final Duration latency;

  @override
  bool get usesSampleData => true;

  /// Rows per page, like a small `take`.
  static const pageSize = 10;

  @override
  Future<PointsTransactionsPage> getTransactions({
    String? cursor,
    PointsDirection? direction,
  }) async {
    await Future<void>.delayed(latency);
    final rows = _transactions().where(
      (row) => switch (direction) {
        PointsDirection.earned => row.points > 0,
        PointsDirection.spent => row.points < 0,
        null => true,
      },
    );
    final start = int.tryParse(cursor ?? '') ?? 0;
    final page = rows.skip(start).take(pageSize).toList();
    final end = start + page.length;
    return PointsTransactionsPage(
      items: page,
      nextCursor: end < rows.length ? '$end' : null,
    );
  }

  /// One sample week: days ago, hour (local), points, reason, title, detail.
  /// Titles and details stand in for the server's texts.
  static const _week = [
    (
      0,
      8,
      100,
      PointsReason.rule,
      'Gym check-in',
      'Includes 2x Sample weekend',
    ),
    (1, 18, 35, PointsReason.rule, 'Training buddy bonus', null),
    (2, 7, 50, PointsReason.rule, 'Gym check-in', null),
    (2, 8, 40, PointsReason.rule, 'Weekly bonus', '4th visit this week'),
    (3, 17, -350, PointsReason.shopSpend, 'Shop reservation', 'Sample straps'),
    (4, 9, 180, PointsReason.shopRefund, 'Shop refund', 'Expired pickup'),
    (5, 12, 20, PointsReason.rule, 'Gym check-in', 'Daily limit: 20 of 50'),
    (6, 10, 150, PointsReason.challengeBonus, 'Challenge reward', '3rd place'),
    (6, 11, 75, PointsReason.staffAward, 'Staff award', null),
  ];

  /// Four sample weeks, newest first.
  List<PointsTransaction> _transactions() {
    // Local days and hours: the history groups rows by the viewer's local date, so a UTC "today" lands on
    // yesterday for a viewer ahead of UTC just after midnight.
    final today = _dateOnly(_clock());
    return [
      for (var week = 0; week < 4; week++)
        for (final (days, hour, points, reason, title, detail) in _week)
          PointsTransaction(
            id: 'sample-$week-$days-$hour',
            occurredAt: DateTime(
              today.year,
              today.month,
              today.day - week * 7 - days,
              hour,
            ).toUtc(),
            points: points,
            reason: reason,
            title: title,
            detail: detail,
          ),
    ]..sort((a, b) => b.occurredAt.compareTo(a.occurredAt));
  }

  @override
  Future<MyPoints> getMyPoints() async {
    await Future<void>.delayed(latency);
    final now = _clock();
    final today = DateTime(now.year, now.month, now.day);
    final monday = today.subtract(Duration(days: today.weekday - 1));
    const visited = {0, 2, 4};

    return MyPoints(
      balance: 1250,
      lifetimePoints: 2600,
      level: const Level(
        number: 3,
        name: 'Sample level 3',
        minLifetimePoints: 2000,
      ),
      nextLevel: const Level(
        number: 4,
        name: 'Sample level 4',
        minLifetimePoints: 3500,
      ),
      pointsToNextLevel: 900,
      streakWeeks: 4,
      bestStreakWeeks: 6,
      weekVisits: visited.length,
      weekTarget: 3,
      weekDays: [
        for (final i in visited)
          DateTime(monday.year, monday.month, monday.day + i),
      ],
      weekBonuses: const [
        WeekBonus(visits: 4, points: 40),
        WeekBonus(visits: 5, points: 75),
      ],
      activeDoubleWindow: DoublePointsWindow(
        name: 'Sample weekend',
        endsAt: today.add(const Duration(days: 2)).toUtc(),
        multiplier: 2,
      ),
    );
  }
}

DateTime _dateOnly(DateTime at) => DateTime(at.year, at.month, at.day);
