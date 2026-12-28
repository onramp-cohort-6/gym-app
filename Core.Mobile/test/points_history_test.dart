import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/points_providers.dart';
import 'package:gymhive/features/points/points_sample_data.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 22: the points history, its filters and its pages.
void main() {
  SamplePointsRepository sample() =>
      SamplePointsRepository(latency: Duration.zero);

  group('sample transactions', () {
    test('come newest first, page by page, until the last page', () async {
      final repository = sample();
      final seen = <PointsTransaction>[];
      String? cursor;
      do {
        final page = await repository.getTransactions(cursor: cursor);
        expect(page.items.length, lessThanOrEqualTo(10));
        seen.addAll(page.items);
        cursor = page.nextCursor;
      } while (cursor != null);
      expect(seen.length, greaterThan(10));
      for (var i = 1; i < seen.length; i++) {
        expect(seen[i - 1].occurredAt.isBefore(seen[i].occurredAt), isFalse);
      }
    });

    test(
      'the newest rows fall on the viewer\'s local today, at any hour',
      () async {
        // Just after local midnight: the UTC date may still be yesterday.
        // Run outside UTC (east of it, for example TZ=Asia/Beirut) to catch the old
        // bug: in UTC the two days are the same and this passes either way.
        final clock = DateTime(2026, 12, 27, 0, 55);
        final page = await SamplePointsRepository(
          latency: Duration.zero,
          clock: () => clock,
        ).getTransactions();
        final newest = page.items.first.occurredAt.toLocal();
        expect(
          DateTime(newest.year, newest.month, newest.day),
          DateTime(2026, 12, 27),
        );
      },
    );

    test('filter earned and spent rows', () async {
      final repository = sample();
      final earned = await repository.getTransactions(
        direction: PointsDirection.earned,
      );
      final spent = await repository.getTransactions(
        direction: PointsDirection.spent,
      );
      expect(earned.items.every((row) => row.points > 0), isTrue);
      expect(spent.items.every((row) => row.points < 0), isTrue);
      expect(spent.items, isNotEmpty);
    });
  });

  test('a gym switch starts again from the first page', () async {
    final container = ProviderContainer(
      overrides: [pointsRepositoryProvider.overrideWithValue(sample())],
    );
    addTearDown(container.dispose);
    container.listen(pointsHistoryProvider, (_, _) {});
    await container.read(pointsHistoryProvider.future);
    await container.read(pointsHistoryProvider.notifier).loadMore();
    expect(container.read(pointsHistoryProvider).value!.items.length, 20);

    container.read(activeGymIdProvider.notifier).set('g2');
    final reloaded = await container.read(pointsHistoryProvider.future);
    expect(reloaded.items.length, 10);
  });

  test('a page that arrives after a gym switch is dropped', () async {
    final container = ProviderContainer(
      overrides: [pointsRepositoryProvider.overrideWithValue(sample())],
    );
    addTearDown(container.dispose);
    container.listen(pointsHistoryProvider, (_, _) {});
    await container.read(pointsHistoryProvider.future);
    final more = container.read(pointsHistoryProvider.notifier).loadMore();
    container.read(activeGymIdProvider.notifier).set('g2');
    await more;
    final reloaded = await container.read(pointsHistoryProvider.future);
    expect(reloaded.items.length, 10);
  });

  test('loadMore appends the next page and stops at the end', () async {
    final container = ProviderContainer(
      overrides: [pointsRepositoryProvider.overrideWithValue(sample())],
    );
    addTearDown(container.dispose);
    final first = await container.read(pointsHistoryProvider.future);
    expect(first.items.length, 10);
    expect(first.hasMore, isTrue);

    final notifier = container.read(pointsHistoryProvider.notifier);
    while (container.read(pointsHistoryProvider).value!.hasMore) {
      await notifier.loadMore();
    }
    final all = container.read(pointsHistoryProvider).value!;
    expect(all.items.length, greaterThan(10));
    expect(all.items.map((row) => row.id).toSet().length, all.items.length);
  });

  Future<ProviderContainer> openHistory(
    WidgetTester tester, {
    String language = 'en',
  }) async {
    final container = ProviderContainer(
      overrides: [pointsRepositoryProvider.overrideWithValue(sample())],
    );
    addTearDown(container.dispose);
    container.read(localeProvider.notifier).select(Locale(language));
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    await tester.pumpAndSettle();
    container.read(routerProvider).go(AppRoutes.points);
    await tester.pumpAndSettle();
    await tester.tap(
      find.byTooltip(language == 'en' ? 'Points history' : 'سجل النقاط'),
    );
    await tester.pumpAndSettle();
    return container;
  }

  testWidgets('opens from points and shows dated rows with details', (
    tester,
  ) async {
    await openHistory(tester);
    expect(find.text('Available balance'), findsOneWidget);
    expect(find.text('Today'), findsOneWidget);
    expect(find.text('Gym check-in'), findsWidgets);
    expect(find.text('Includes 2x Sample weekend'), findsWidgets);
  });

  testWidgets('the Spent filter shows only spent rows', (tester) async {
    await openHistory(tester);
    await tester.tap(find.text('Spent'));
    await tester.pumpAndSettle();
    expect(find.text('Shop reservation'), findsWidgets);
    expect(find.text('Gym check-in'), findsNothing);
    expect(find.textContaining('+'), findsNothing);
  });

  testWidgets('scrolling to the end loads the next page', (tester) async {
    final container = await openHistory(tester);
    int loaded() => container.read(pointsHistoryProvider).value!.items.length;
    expect(loaded(), 10);
    for (var i = 0; i < 10; i++) {
      await tester.drag(find.byType(Scrollable).last, const Offset(0, -800));
      await tester.pumpAndSettle();
    }
    expect(loaded(), greaterThan(10));
  });

  testWidgets('works in Arabic', (tester) async {
    await openHistory(tester, language: 'ar');
    expect(find.text('اليوم'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
}
