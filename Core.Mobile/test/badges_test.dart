import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/check_in_revision_provider.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/badges/badges_models.dart';
import 'package:gymhive/features/badges/badges_providers.dart';
import 'package:gymhive/features/badges/badges_sample_data.dart';
import 'package:gymhive/features/badges/sections/badge_tile.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 23: the eight badges, earned or locked with progress.
void main() {
  GymBadge badge({bool earned = false, int current = 4, int target = 12}) =>
      GymBadge(
        code: 'IronHabit',
        name: 'Iron Habit',
        description: '',
        iconKey: 'badge-ironhabit',
        isEarned: earned,
        awardedAt: null,
        progressCurrent: current,
        progressTarget: target,
      );

  test('progress is full once earned and safe without a target', () {
    expect(badge().progress, closeTo(1 / 3, 0.001));
    expect(badge(earned: true).progress, 1);
    expect(badge(target: 0).progress, 0);
  });

  test('every badge has its own icon', () async {
    final badges = await SampleBadgesRepository(latency: Duration.zero)
        .getMyBadges();
    final icons = badges.items.map((badge) => badgeIcon(badge.iconKey)).toSet();
    expect(icons.length, 8);
    expect(icons, isNot(contains(badgeIcon('unknown'))));
  });

  test('the sample has all eight badge codes', () async {
    final badges = await SampleBadgesRepository(latency: Duration.zero)
        .getMyBadges();
    expect(badges.items.map((badge) => badge.code), [
      'FirstStep',
      'Regular',
      'IronHabit',
      'Comeback',
      'TrainingBuddy',
      'Recruiter',
      'Challenger',
      'Podium',
    ]);
    expect(
      badges.earnedCount,
      badges.items.where((badge) => badge.isEarned).length,
    );
  });

  test('badges load again after a gym switch or a check-in', () async {
    final repository = _CountingBadges();
    final container = ProviderContainer(
      overrides: [badgesRepositoryProvider.overrideWithValue(repository)],
    );
    addTearDown(container.dispose);
    container.listen(myBadgesProvider, (_, _) {});
    await container.read(myBadgesProvider.future);
    container.read(activeGymIdProvider.notifier).set('g2');
    await container.read(myBadgesProvider.future);
    container.read(checkInRevisionProvider.notifier).bump();
    await container.read(myBadgesProvider.future);
    expect(repository.calls, 3);
  });

  Future<void> openBadges(
    WidgetTester tester, {
    String language = 'en',
    double textScale = 1,
    bool hasData = true,
  }) async {
    final container = ProviderContainer(
      overrides: [
        badgesRepositoryProvider.overrideWithValue(
          hasData ? SampleBadgesRepository(latency: Duration.zero) : null,
        ),
      ],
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
    container.read(routerProvider).go(AppRoutes.badges);
    await tester.pumpAndSettle();
  }

  testWidgets('shows the count, earned dates and locked progress', (
    tester,
  ) async {
    await openBadges(tester);
    expect(find.textContaining('Sample data'), findsOneWidget);
    expect(find.text('5 of 8 earned'), findsOneWidget);
    expect(find.textContaining('Earned '), findsWidgets);

    await tester.scrollUntilVisible(
      find.text('Locked · 4 / 12'),
      200,
      scrollable: find.byType(Scrollable).last,
    );
    await tester.tap(find.text('Iron Habit'));
    await tester.pumpAndSettle();
    expect(find.text('Locked · 4 / 12'), findsNWidgets(2));
  });

  testWidgets('without a data source it is coming soon', (tester) async {
    await openBadges(tester, hasData: false);
    expect(find.text('Coming soon'), findsOneWidget);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('fits with large text ($language)', (tester) async {
      await openBadges(tester, language: language, textScale: 2);
      await tester.drag(find.byType(Scrollable).last, const Offset(0, -4000));
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
    });
  }
}

/// Counts how often the badges are loaded.
class _CountingBadges extends SampleBadgesRepository {
  _CountingBadges() : super(latency: Duration.zero);

  var calls = 0;

  @override
  Future<MyBadges> getMyBadges() {
    calls++;
    return super.getMyBadges();
  }
}
