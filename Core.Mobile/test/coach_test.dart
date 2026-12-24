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

/// Records what was sent; can lose the first [failures] answers and refuse the
/// item [full].
class _Recording extends SampleCoachRepository {
  _Recording({this.failures = 0, this.full}) : super(latency: Duration.zero);

  int failures;
  final String? full;
  final sent = <List<String>>[];
  final keys = <String>[];

  @override
  Future<List<CoachBookingResult>> requestBookings(
    String planId,
    List<String> itemIds, {
    required String idempotencyKey,
  }) async {
    keys.add(idempotencyKey);
    if (failures > 0) {
      failures--;
      throw const CoachException(CoachFailure.offline);
    }
    sent.add(itemIds);
    final results = await super.requestBookings(
      planId,
      itemIds,
      idempotencyKey: idempotencyKey,
    );
    return [
      for (final r in results)
        r.itemId == full
            ? CoachBookingResult(
                itemId: r.itemId,
                errorCode: 'Booking.SessionFull',
              )
            : r,
    ];
  }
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

  testWidgets('nothing is booked until the member confirms', (tester) async {
    final repository = _Recording();
    await openCoach(tester, repository: repository);
    await tapText(tester, 'Generate my plan');
    await tapText(tester, 'Accept plan');
    await tapText(tester, 'Review booking requests (3)');
    await tapText(tester, 'Send booking requests (3)');
    expect(find.text('Send these requests?'), findsOneWidget);
    await tester.tap(find.text('Cancel'));
    await tester.pumpAndSettle();
    expect(repository.sent, isEmpty);

    await tapText(tester, 'Send booking requests (3)');
    await tester.tap(find.text('Send requests'));
    await tester.pumpAndSettle();
    expect(repository.sent.single, ['i1', 'i2', 'i4']);
    expect(find.text('Requested'), findsWidgets);
    expect(find.textContaining('Send booking requests'), findsNothing);
    await tapText(tester, 'Go to My bookings');
    expect(find.text('MY BOOKINGS'), findsOneWidget);
  });

  testWidgets('a retry after no answer reuses the key, and a refused item '
      'can be sent again', (tester) async {
    final repository = _Recording(failures: 1, full: 'i2');
    final container = await openCoach(tester, repository: repository);
    final plan = await repository.createPlan(
      const CoachPlanRequest(
        goal: CoachGoal.buildStrength,
        experience: CoachExperience.beginner,
        preferredTimes: [],
      ),
    );
    await repository.accept(plan.id);
    final bookings = container.read(coachBookingsProvider(plan.id).notifier);
    expect(await bookings.send({'i1', 'i2'}), CoachFailure.offline);
    expect(await bookings.send({'i1', 'i2'}), null);
    expect(repository.keys[0], repository.keys[1]);
    container.read(routerProvider).go(AppRoutes.coachBookingsFor(plan.id));
    await tester.pumpAndSettle();
    expect(find.text('This session is full'), findsOneWidget);
    await tester.scrollUntilVisible(
      find.text('Send booking requests (2)'),
      200,
      scrollable: find.byType(Scrollable).last,
    );
    expect(find.text('Send booking requests (2)'), findsOneWidget);
  });

  testWidgets('a draft plan cannot be booked', (tester) async {
    final repository = SampleCoachRepository(latency: Duration.zero);
    await openCoach(tester, repository: repository);
    await tapText(tester, 'Generate my plan');
    final container = ProviderScope.containerOf(
      tester.element(find.text('Draft plan')),
    );
    container.read(routerProvider).go(AppRoutes.coachBookingsFor('cp1'));
    await tester.pumpAndSettle();
    expect(find.text('Accept the plan before booking.'), findsOneWidget);
  });

  testWidgets('Arabic keeps Western digits', (tester) async {
    await openCoach(tester, language: 'ar');
    expect(find.text('خطّط أسبوعك'), findsOneWidget);
    expect(find.textContaining(RegExp('[٠-٩]')), findsNothing);
    expect(find.textContaining('6:00'), findsWidgets);
  });
}
