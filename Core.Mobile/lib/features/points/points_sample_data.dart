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
