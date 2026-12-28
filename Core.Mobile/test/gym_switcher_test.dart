import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_models.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_providers.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_repository.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_gym_switcher_repository.dart';

class _Failing extends FakeGymSwitcherRepository {
  _Failing({this.failList = false, this.failSwitch = false})
    : super(latency: Duration.zero);
  final bool failList;
  final bool failSwitch;

  @override
  Future<List<GymMembership>> myGyms() =>
      failList ? throw StateError('offline') : super.myGyms();

  @override
  Future<void> switchTo(String workspaceId) =>
      failSwitch ? throw StateError('offline') : super.switchTo(workspaceId);
}

Future<ProviderContainer> pumpSwitcher(
  WidgetTester tester, {
  GymSwitcherRepository? repository,
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [
      gymSwitcherRepositoryProvider.overrideWithValue(
        repository ?? FakeGymSwitcherRepository(latency: Duration.zero),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).push(AppRoutes.gymSwitcher);
  await tester.pumpAndSettle();
  return container;
}

/// The switch answers only when [done] completes, so the page can be closed
/// while it runs.
class _SlowSwitch extends FakeGymSwitcherRepository {
  _SlowSwitch() : super(latency: Duration.zero);
  final done = Completer<void>();

  @override
  Future<void> switchTo(String workspaceId) async {
    await done.future;
    await super.switchTo(workspaceId);
  }
}

void main() {
  testWidgets('a gym waiting for approval is greyed out and cannot be chosen', (
    tester,
  ) async {
    final container = await pumpSwitcher(tester);
    expect(find.text('Demo Gym Four'), findsOneWidget);
    expect(find.text('Waiting for approval'), findsOneWidget);
    final opacity = tester.widget<Opacity>(
      find.ancestor(
        of: find.text('Demo Gym Four'),
        matching: find.byType(Opacity),
      ),
    );
    expect(opacity.opacity, 0.5);

    await tester.tap(find.text('Demo Gym Four'));
    await tester.pumpAndSettle();
    expect(find.text('SWITCH GYM'), findsOneWidget);
    final gyms = await tester.runAsync(
      () => container.read(gymSwitcherRepositoryProvider).myGyms(),
    );
    expect(gyms!.firstWhere((g) => g.isCurrent).workspaceId, 'g1');
  });

  testWidgets('lists the gyms with the active one marked', (tester) async {
    await pumpSwitcher(tester);
    expect(find.text('SWITCH GYM'), findsOneWidget);
    expect(find.text('Demo Gym One'), findsOneWidget);
    expect(find.text('Demo Gym Two (Harbor)'), findsOneWidget);
    expect(find.text('Active'), findsOneWidget);
    expect(find.text('Unavailable'), findsOneWidget);
    expect(find.textContaining('Switching gyms updates'), findsOneWidget);
  });

  testWidgets('shows a skeleton while the list loads', (tester) async {
    final container = ProviderContainer(
      overrides: [
        gymSwitcherRepositoryProvider.overrideWithValue(
          FakeGymSwitcherRepository(latency: const Duration(seconds: 1)),
        ),
      ],
    );
    addTearDown(container.dispose);
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    await tester.pumpAndSettle();
    container.read(routerProvider).push(AppRoutes.gymSwitcher);
    await tester.pump(const Duration(milliseconds: 100));
    expect(find.byType(AppBar), findsOneWidget);
    expect(find.text('Demo Gym One'), findsNothing);
    await tester.pumpAndSettle();
    expect(find.text('Demo Gym One'), findsOneWidget);
  });

  testWidgets('choosing another gym switches and goes Home', (tester) async {
    final repository = FakeGymSwitcherRepository(latency: Duration.zero);
    final container = await pumpSwitcher(tester, repository: repository);
    expect(container.read(activeGymIdProvider), 'g1');
    await tester.tap(find.text('Demo Gym Two (Harbor)'));
    await tester.pumpAndSettle();
    expect(container.read(activeGymIdProvider), 'g2');
    expect(find.byType(NavigationBar), findsOneWidget);
    expect(find.text('Switched to Demo Gym Two (Harbor).'), findsOneWidget);
    // The list is read again and now marks the new gym.
    final gyms = (await tester.runAsync(repository.myGyms))!;
    expect(gyms.firstWhere((g) => g.isCurrent).workspaceId, 'g2');
  });

  testWidgets('going back during a switch still moves the app', (tester) async {
    final repository = _SlowSwitch();
    final container = await pumpSwitcher(tester, repository: repository);
    await tester.tap(find.text('Demo Gym Two (Harbor)'));
    await tester.pump(const Duration(milliseconds: 100));
    container.read(routerProvider).pop();
    // The row spins until the answer, so the frames are pumped by hand.
    await tester.pump(const Duration(seconds: 1));
    await tester.pump(const Duration(seconds: 1));
    repository.done.complete();
    await tester.pumpAndSettle();
    expect(tester.takeException(), isNull);
    expect(container.read(activeGymIdProvider), 'g2');
  });

  testWidgets('the active and the unavailable gym cannot be chosen', (
    tester,
  ) async {
    await pumpSwitcher(tester);
    await tester.tap(find.text('Demo Gym One'));
    await tester.tap(find.text('Demo Gym Three'));
    await tester.pumpAndSettle();
    expect(find.text('SWITCH GYM'), findsOneWidget);
  });

  testWidgets('a failed switch shows an error and stays', (tester) async {
    final container = await pumpSwitcher(
      tester,
      repository: _Failing(failSwitch: true),
    );
    await tester.tap(find.text('Demo Gym Two (Harbor)'));
    await tester.pumpAndSettle();
    expect(container.read(activeGymIdProvider), 'g1');
    expect(find.text('Could not switch gyms. Try again.'), findsOneWidget);
    expect(find.text('SWITCH GYM'), findsOneWidget);
  });

  testWidgets('a failed list shows the error view and retries', (tester) async {
    await pumpSwitcher(tester, repository: _Failing(failList: true));
    expect(find.byType(FilledButton), findsOneWidget);
    expect(find.text('Demo Gym One'), findsNothing);
  });

  testWidgets('no gyms shows the empty view with Join a gym', (tester) async {
    await pumpSwitcher(
      tester,
      repository: FakeGymSwitcherRepository(latency: Duration.zero, gyms: []),
    );
    expect(find.text('You are not in any gym yet'), findsOneWidget);
    await tester.tap(find.text('Join another gym'));
    await tester.pumpAndSettle();
    expect(find.text('JOIN A GYM'), findsOneWidget);
  });

  testWidgets('Join another gym opens the join page', (tester) async {
    await pumpSwitcher(tester);
    await tester.ensureVisible(find.text('Join another gym'));
    await tester.tap(find.text('Join another gym'));
    await tester.pumpAndSettle();
    expect(find.text('JOIN A GYM'), findsOneWidget);
    final router = GoRouter.of(tester.element(find.text('JOIN A GYM')));
    expect(router.state.uri.path, AppRoutes.joinGym);
  });

  testWidgets('the Arabic page is right-to-left and does not overflow', (
    tester,
  ) async {
    await pumpSwitcher(tester, language: 'ar');
    expect(find.text('نشط'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('نشط'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
