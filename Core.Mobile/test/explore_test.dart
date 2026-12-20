import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:material_ui/material_ui.dart';

Future<ProviderContainer> openExplore(
  WidgetTester tester, {
  Set<String> off = const {},
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [
      featureSwitchesProvider.overrideWithValue(FeatureSwitches(off: off)),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.explore);
  await tester.pumpAndSettle();
  return container;
}

void main() {
  testWidgets('every card is shown while all features are on', (tester) async {
    await openExplore(tester);
    for (final title in [
      'Challenges',
      'Leaderboard',
      'AI coach',
      'AI gym assistant',
      'Classes and training',
    ]) {
      expect(find.text(title), findsOneWidget);
    }
    await tester.scrollUntilVisible(find.text('Club shop'), 200);
    expect(find.text('Training partners'), findsOneWidget);
    expect(find.text('Club shop'), findsOneWidget);
  });

  testWidgets('a card whose feature is off is hidden', (tester) async {
    await openExplore(
      tester,
      off: {FeatureKeys.shop, FeatureKeys.aiCoach, FeatureKeys.challenges},
    );
    expect(find.text('Challenges'), findsNothing);
    expect(find.text('AI coach'), findsNothing);
    expect(find.text('Leaderboard'), findsOneWidget);
    await tester.scrollUntilVisible(find.text('Training partners'), 200);
    expect(find.text('Club shop'), findsNothing);
  });

  testWidgets('the Leaderboard card follows the check-in switch', (
    tester,
  ) async {
    await openExplore(tester, off: {FeatureKeys.checkIn});
    expect(find.text('Leaderboard'), findsNothing);
    expect(find.text('Challenges'), findsOneWidget);
  });

  testWidgets('with every switch off the empty state shows', (tester) async {
    await openExplore(
      tester,
      off: {
        FeatureKeys.challenges,
        FeatureKeys.checkIn,
        FeatureKeys.shop,
        FeatureKeys.services,
        FeatureKeys.trainTogether,
        FeatureKeys.aiAssistant,
        FeatureKeys.aiCoach,
      },
    );
    expect(find.text('Leaderboard'), findsNothing);
    expect(find.text('Nothing to explore yet'), findsOneWidget);
  });

  testWidgets('a card opens its feature and back returns to Explore', (
    tester,
  ) async {
    await openExplore(tester);
    await tester.tap(find.text('Challenges'));
    await tester.pumpAndSettle();
    expect(find.text('CHALLENGES'), findsOneWidget);
    final router = ProviderScope.containerOf(
      tester.element(find.byType(Scaffold).first),
    ).read(routerProvider);
    router.pop();
    await tester.pumpAndSettle();
    expect(find.text('EXPLORE'), findsOneWidget);
  });

  testWidgets('the Arabic hub is right-to-left and does not overflow', (
    tester,
  ) async {
    await openExplore(tester, language: 'ar');
    expect(find.text('التحديات'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('التحديات'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
