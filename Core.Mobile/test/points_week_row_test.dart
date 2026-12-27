import 'dart:io';

import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/points_providers.dart';
import 'package:gymhive/features/points/points_repository.dart';
import 'package:gymhive/features/points/sections/points_sections.dart';
import 'package:material_ui/material_ui.dart';

const _level = Level(number: 3, name: 'L3', minLifetimePoints: 2000);

final _points = MyPoints(
  balance: 1250,
  lifetimePoints: 2600,
  level: _level,
  nextLevel: null,
  pointsToNextLevel: null,
  streakWeeks: 4,
  bestStreakWeeks: 6,
  weekVisits: 3,
  weekTarget: 3,
  weekDays: [
    for (final day in [14, 16, 18]) DateTime(2026, 12, day),
  ],
  weekBonuses: const [],
  activeDoubleWindow: null,
);

class _Points implements PointsRepository {
  @override
  bool get usesSampleData => false;

  @override
  Future<MyPoints> getMyPoints() async => _points;

  @override
  Future<PointsTransactionsPage> getTransactions({
    String? cursor,
    PointsDirection? direction,
  }) async => const PointsTransactionsPage(items: [], nextCursor: null);
}

/// Loads the app fonts: the default test font is too narrow to show a gap.
Future<void> _loadFonts() async {
  Future<void> load(String family, List<String> files) async {
    final loader = FontLoader(family);
    for (final file in files) {
      final bytes = await File('assets/fonts/$file').readAsBytes();
      loader.addFont(Future.value(ByteData.sublistView(bytes)));
    }
    await loader.load();
  }

  await load('Inter', ['Inter-Variable.ttf']);
  await load('Barlow Condensed', [
    'BarlowCondensed-Bold.ttf',
    'BarlowCondensed-ExtraBold.ttf',
  ]);
  await load('IBM Plex Sans Arabic', [
    'IBMPlexSansArabic-Regular.ttf',
    'IBMPlexSansArabic-Medium.ttf',
    'IBMPlexSansArabic-SemiBold.ttf',
    'IBMPlexSansArabic-Bold.ttf',
  ]);
}

void main() {
  setUpAll(_loadFonts);

  for (final language in ['en', 'ar']) {
    for (final width in [320.0, 390.0, 430.0]) {
      testWidgets(
        'the week count ends at the end edge of its card ($language, $width)',
        (tester) async {
          tester.view.devicePixelRatio = 1;
          tester.view.physicalSize = Size(width, 900);
          addTearDown(tester.view.reset);
          final container = ProviderContainer(
            overrides: [pointsRepositoryProvider.overrideWithValue(_Points())],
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

          final card = find.byType(WeekCard);
          expect(card, findsOneWidget);
          final count = find.descendant(
            of: card,
            matching: find.textContaining(language == 'en' ? 'of' : '3'),
          );
          final row = tester.getRect(
            find.descendant(of: card, matching: find.byType(Row)).first,
          );
          final text = tester.getRect(count.first);
          // English ends at the right edge, Arabic (RTL) at the left edge.
          final gap = language == 'en'
              ? row.right - text.right
              : text.left - row.left;
          expect(gap, lessThan(1), reason: 'the count sits at the end edge');
        },
      );
    }
  }
}
