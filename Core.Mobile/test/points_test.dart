import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/check_in/check_in_providers.dart';
import 'package:gymhive/features/check_in/check_in_sample_data.dart';
import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/points_providers.dart';
import 'package:gymhive/features/points/points_repository.dart';
import 'package:gymhive/features/points/points_sample_data.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 21: points and level, with sample data.
class _FixedPoints implements PointsRepository {
  _FixedPoints(this.points);

  final MyPoints points;

  @override
  bool get usesSampleData => false;

  @override
  Future<MyPoints> getMyPoints() async => points;

  @override
  Future<PointsTransactionsPage> getTransactions({
    String? cursor,
    PointsDirection? direction,
  }) async => const PointsTransactionsPage(items: [], nextCursor: null);
}

/// Counts how often the points are loaded.
class _CountingPoints extends _FixedPoints {
  _CountingPoints(super.points);

  var calls = 0;

  @override
  Future<MyPoints> getMyPoints() {
    calls++;
    return super.getMyPoints();
  }
}

/// Answers once, then fails like a lost connection.
class _FailsAfterFirst extends _FixedPoints {
  _FailsAfterFirst(super.points);

  var _first = true;

  @override
  Future<MyPoints> getMyPoints() async {
    if (!_first) throw Exception('connection lost');
    _first = false;
    return points;
  }
}

const _level3 = Level(number: 3, name: 'L3', minLifetimePoints: 2000);
const _level4 = Level(number: 4, name: 'L4', minLifetimePoints: 3500);

MyPoints _points({
  int lifetime = 2600,
  Level? next = _level4,
  DoublePointsWindow? window,
  int best = 6,
}) => MyPoints(
  balance: 1250,
  lifetimePoints: lifetime,
  level: _level3,
  nextLevel: next,
  pointsToNextLevel: next == null ? null : next.minLifetimePoints - lifetime,
  streakWeeks: 4,
  bestStreakWeeks: best,
  weekVisits: 4,
  weekTarget: 3,
  weekDays: [
    for (final day in [14, 16, 18, 20]) DateTime(2026, 12, day),
  ],
  weekBonuses: const [
    WeekBonus(visits: 4, points: 40),
    WeekBonus(visits: 5, points: 75),
  ],
  activeDoubleWindow: window,
);

Future<ProviderContainer> openPoints(
  WidgetTester tester, {
  required PointsRepository? repository,
  String language = 'en',
  double textScale = 1,
}) async {
  final container = ProviderContainer(
    overrides: [pointsRepositoryProvider.overrideWithValue(repository)],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(
      container: container,
      child: MediaQuery(
        data: MediaQueryData(textScaler: TextScaler.linear(textScale)),
        child: const GymhiveApp(),
      ),
    ),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.points);
  await tester.pumpAndSettle();
  return container;
}

Future<void> scrollTo(WidgetTester tester, String text) =>
    tester.scrollUntilVisible(
      find.text(text),
      200,
      scrollable: find.byType(Scrollable).last,
    );

void main() {
  group('MyPoints.levelProgress', () {
    test('runs from this level to the next', () {
      expect(_points(lifetime: 2000).levelProgress, 0);
      expect(_points(lifetime: 2750).levelProgress, 0.5);
      expect(_points(lifetime: 9000).levelProgress, 1);
    });

    test('is full at the top level', () {
      expect(_points(next: null).levelProgress, 1);
    });
  });

  test('the week runs Monday to Sunday and marks the visited dates', () {
    final week = _points().week(DateTime(2030));
    expect(week.map((day) => day.date.day), [14, 15, 16, 17, 18, 19, 20]);
    expect(week.where((day) => day.visited).length, 4);
    expect(week.first.date.weekday, DateTime.monday);
  });

  group('points load again', () {
    late _CountingPoints repository;
    late ProviderContainer container;

    setUp(() {
      repository = _CountingPoints(_points());
      container = ProviderContainer(
        overrides: [
          pointsRepositoryProvider.overrideWithValue(repository),
          checkInRepositoryProvider.overrideWithValue(
            SampleCheckInRepository(latency: Duration.zero),
          ),
        ],
      );
      addTearDown(container.dispose);
      container.listen(myPointsProvider, (_, _) {});
    });

    test('after a gym switch', () async {
      await container.read(myPointsProvider.future);
      container.read(activeGymIdProvider.notifier).set('g2');
      await container.read(myPointsProvider.future);
      expect(repository.calls, 2);
    });

    test('after a check-in', () async {
      await container.read(myPointsProvider.future);
      await container
          .read(checkInControllerProvider.notifier)
          .submitSample(SampleScan.atGym);
      await container.read(myPointsProvider.future);
      expect(repository.calls, 2);
    });
  });

  testWidgets('shows balance, level, week, bonuses and both streaks', (
    tester,
  ) async {
    await openPoints(
      tester,
      repository: _FixedPoints(
        _points(
          window: DoublePointsWindow(
            name: 'Weekend',
            endsAt: DateTime.utc(2026, 12, 20, 21),
            multiplier: 2,
          ),
        ),
      ),
    );
    expect(find.text('1,250 pts'), findsOneWidget);
    expect(find.text('2,600'), findsOneWidget);
    expect(find.text('Level 3 · L3'), findsOneWidget);
    expect(find.text('900 pts to level 4'), findsOneWidget);
    expect(find.textContaining('Weekend: 2x points until'), findsOneWidget);
    expect(find.textContaining('Sample data'), findsNothing);

    await scrollTo(tester, 'Bonus at 5 visits');
    expect(find.text('4 of 3 visits'), findsOneWidget);
    expect(find.text('+40 pts'), findsOneWidget);
    await scrollTo(tester, 'Best streak');
    expect(find.text('4 weeks'), findsOneWidget);
    expect(find.text('6 weeks'), findsOneWidget);
  });

  testWidgets('opening the page again shows the current balance', (
    tester,
  ) async {
    final repository = _CountingPoints(_points());
    final container = await openPoints(tester, repository: repository);
    expect(repository.calls, 1);

    container.read(routerProvider).go(AppRoutes.profile);
    await tester.pumpAndSettle();
    container.read(routerProvider).go(AppRoutes.points);
    await tester.pumpAndSettle();
    expect(repository.calls, 2);
  });

  testWidgets('a failed pull to refresh shows the error state', (tester) async {
    await openPoints(tester, repository: _FailsAfterFirst(_points()));
    expect(find.text('1,250 pts'), findsOneWidget);

    await tester.fling(
      find.byType(Scrollable).last,
      const Offset(0, 400),
      1000,
    );
    await tester.pumpAndSettle();
    expect(tester.takeException(), isNull);
    expect(find.text('1,250 pts'), findsNothing);
    expect(find.text('Try again'), findsOneWidget);
  });

  testWidgets('the top level has no next-level goal', (tester) async {
    await openPoints(tester, repository: _FixedPoints(_points(next: null)));
    expect(find.text('You reached the top level.'), findsOneWidget);
    expect(find.textContaining('pts to level'), findsNothing);
  });

  testWidgets('sample data shows the banner', (tester) async {
    await openPoints(
      tester,
      repository: SamplePointsRepository(latency: Duration.zero),
    );
    expect(find.textContaining('Sample data'), findsOneWidget);
  });

  testWidgets('without a data source it is coming soon', (tester) async {
    await openPoints(tester, repository: null);
    expect(find.text('Coming soon'), findsOneWidget);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('fits with large text ($language)', (tester) async {
      await openPoints(
        tester,
        repository: SamplePointsRepository(latency: Duration.zero),
        language: language,
        textScale: 2,
      );
      await tester.drag(find.byType(Scrollable).last, const Offset(0, -3000));
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
    });
  }
}
