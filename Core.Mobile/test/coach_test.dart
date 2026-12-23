import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/features/coach/coach_providers.dart';
import 'package:gymhive/features/coach/coach_repository.dart';
import 'package:gymhive/features/coach/coach_sample_data.dart';
import 'package:material_ui/material_ui.dart';

Future<ProviderContainer> openCoach(
  WidgetTester tester, {
  CoachRepository? repository,
  bool hasRepository = true,
  Set<String> off = const {},
  String language = 'en',
  String route = AppRoutes.coach,
}) async {
  final source = repository ?? SampleCoachRepository(latency: Duration.zero);
  final container = ProviderContainer(
    overrides: [
      coachRepositoryProvider.overrideWithValue(hasRepository ? source : null),
      featureSwitchesProvider.overrideWithValue(FeatureSwitches(off: off)),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(route);
  await tester.pumpAndSettle();
  return container;
}

Future<void> tapText(WidgetTester tester, String text) async {
  await tester.scrollUntilVisible(
    find.text(text),
    200,
    scrollable: find.byType(Scrollable).last,
  );
  await tester.ensureVisible(find.text(text));
  await tester.pumpAndSettle();
  await tester.tap(find.text(text));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('the form makes a draft plan with the disclaimer', (
    tester,
  ) async {
    await openCoach(tester);
    expect(find.textContaining('Sample data'), findsOneWidget);
    expect(find.text('From your profile'), findsOneWidget);
    await tapText(tester, 'Generate my plan');
    expect(find.text('Draft plan'), findsOneWidget);
    expect(find.textContaining('not medical advice'), findsOneWidget);
  });

  testWidgets('each session shows its price and whether it needs approval', (
    tester,
  ) async {
    await openCoach(tester);
    await tapText(tester, 'Generate my plan');
    for (final line in [
      r'$55 · Needs staff approval',
      r'$18 · Needs staff approval',
      'Included · Confirmed at once',
    ]) {
      await tester.scrollUntilVisible(
        find.text(line),
        200,
        scrollable: find.byType(Scrollable).last,
      );
      expect(find.text(line), findsOneWidget);
    }
  });

  testWidgets('a plan link is coming soon when the coach is off', (
    tester,
  ) async {
    await openCoach(
      tester,
      off: {FeatureKeys.aiCoach},
      route: AppRoutes.coachPlan('cp1'),
    );
    expect(find.text('This plan was not found.'), findsNothing);
    expect(find.text('Coming soon'), findsWidgets);
  });

  testWidgets('accepting keeps the plan and removes the two choices', (
    tester,
  ) async {
    await openCoach(tester);
    await tapText(tester, 'Generate my plan');
    await tapText(tester, 'Accept plan');
    expect(find.text('Accept plan'), findsNothing);
    expect(find.text('Decline plan'), findsNothing);
    await tester.scrollUntilVisible(
      find.text('Accepted'),
      -200,
      scrollable: find.byType(Scrollable).last,
    );
    expect(find.text('Accepted'), findsOneWidget);
  });

  testWidgets('declining asks first', (tester) async {
    final repository = SampleCoachRepository(latency: Duration.zero);
    await openCoach(tester, repository: repository);
    await tapText(tester, 'Generate my plan');
    await tapText(tester, 'Decline plan');
    expect(find.text('Decline this plan?'), findsOneWidget);
    expect((await repository.plan('cp1')).status, CoachPlanStatus.draft);
    await tester.tap(find.text('Decline plan').last);
    await tester.pumpAndSettle();
    expect((await repository.plan('cp1')).status, CoachPlanStatus.declined);
  });

  testWidgets('no matching sessions is explained on the form', (tester) async {
    await openCoach(
      tester,
      repository: SampleCoachRepository(
        latency: Duration.zero,
        failWith: CoachFailure.noMatchingSessions,
      ),
    );
    await tapText(tester, 'Generate my plan');
    expect(find.textContaining('No sessions match'), findsOneWidget);
  });

  testWidgets('an unknown plan says it was not found', (tester) async {
    await openCoach(tester, route: AppRoutes.coachPlan('nope'));
    expect(find.text('This plan was not found.'), findsOneWidget);
  });

  testWidgets('without a data source, or switched off, it is coming soon', (
    tester,
  ) async {
    await openCoach(tester, hasRepository: false);
    expect(find.text('Generate my plan'), findsNothing);
    await openCoach(tester, off: {FeatureKeys.aiCoach});
    expect(find.text('Generate my plan'), findsNothing);
  });

  testWidgets('Arabic keeps Western digits', (tester) async {
    await openCoach(tester, language: 'ar');
    expect(find.text('خطّط أسبوعك'), findsOneWidget);
    expect(find.textContaining(RegExp('[٠-٩]')), findsNothing);
    expect(find.textContaining('6:00'), findsWidgets);
  });
}
