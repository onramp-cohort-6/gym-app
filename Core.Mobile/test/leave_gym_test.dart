import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_providers.dart';
import 'package:gymhive/features/join_gym/join_gym_providers.dart';
import 'package:gymhive/features/leave_gym/leave_gym_models.dart';
import 'package:gymhive/features/leave_gym/leave_gym_providers.dart';
import 'package:gymhive/features/leave_gym/leave_gym_repository.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart'
    show ApiException, ApiFailureKind;
import 'package:material_ui/material_ui.dart';

import 'support/fake_gym_switcher_repository.dart';
import 'support/fake_leave_gym_repository.dart';
import 'support/fake_join_gym_repository.dart';

class _Failing extends FakeLeaveGymRepository {
  _Failing({this.failInfo = false, this.failLeave = false})
    : super(latency: Duration.zero);
  final bool failInfo;
  final bool failLeave;

  @override
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  }) => failLeave
      ? throw StateError('offline')
      : super.leave(workspaceId: workspaceId, hideContent: hideContent);

  @override
  Future<LeaveGymInfo> currentGym(String workspaceId) =>
      failInfo ? throw StateError('offline') : super.currentGym(workspaceId);
}

Future<ProviderContainer> openLeave(
  WidgetTester tester, {
  required LeaveGymRepository repository,
  String language = 'en',
  String activeGym = 'g1',
}) async {
  final container = ProviderContainer(
    overrides: [
      leaveGymRepositoryProvider.overrideWithValue(repository),
      gymSwitcherRepositoryProvider.overrideWithValue(
        FakeGymSwitcherRepository(latency: Duration.zero),
      ),
      joinGymRepositoryProvider.overrideWithValue(
        FakeJoinGymRepository(latency: Duration.zero),
      ),
    ],
  );
  container.read(activeGymIdProvider.notifier).set(activeGym);
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.profile);
  await tester.pumpAndSettle();
  container.read(routerProvider).push(AppRoutes.leaveGym);
  await tester.pumpAndSettle();
  return container;
}

/// The leave answers only when [done] completes, so the page can be closed
/// while it runs.
class _SlowLeave extends FakeLeaveGymRepository {
  _SlowLeave({super.memberOf}) : super(latency: Duration.zero);
  final done = Completer<void>();

  @override
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  }) async {
    await done.future;
    return super.leave(workspaceId: workspaceId, hideContent: hideContent);
  }
}

class _Refusing extends FakeLeaveGymRepository {
  _Refusing(this.code) : super(latency: Duration.zero);
  final String code;

  @override
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  }) => throw ApiException(
    kind: ApiFailureKind.response,
    status: 409,
    code: code,
  );
}

/// The leave works but moving to the next gym fails, until [heal] is set.
class _SwitchFailing extends FakeLeaveGymRepository {
  _SwitchFailing() : super(latency: Duration.zero);
  bool heal = false;

  @override
  Future<NextGym?> leave({
    required String workspaceId,
    required bool hideContent,
  }) async {
    final next = await super.leave(
      workspaceId: workspaceId,
      hideContent: hideContent,
    );
    return next == null
        ? null
        : NextGym(
            workspaceId: next.workspaceId,
            name: next.name,
            switched: false,
          );
  }

  @override
  Future<void> switchTo(String workspaceId) async {
    if (!heal) throw StateError('offline');
    await super.switchTo(workspaceId);
  }
}

void main() {
  FakeLeaveGymRepository fake() =>
      FakeLeaveGymRepository(latency: Duration.zero);

  testWidgets('shows the gym, what is lost and that chats are covered', (
    tester,
  ) async {
    await openLeave(tester, repository: fake());
    expect(find.text('Leave Demo Gym One?'), findsOneWidget);
    expect(find.textContaining('chats'), findsWidgets);
    expect(find.textContaining('does not delete your GYMHIVE'), findsOneWidget);
    expect(find.text('Keep my content'), findsOneWidget);
    expect(find.text('Ask to hide my content'), findsOneWidget);
  });

  testWidgets('keep is the default and leaving asks first', (tester) async {
    final repository = fake();
    await openLeave(tester, repository: repository);
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    expect(find.text('Leave Demo Gym One?'), findsNWidgets(2)); // page + dialog
    await tester.tap(find.text('Cancel').last);
    await tester.pumpAndSettle();
    expect(repository.lastHideContent, isNull);

    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    expect(repository.lastHideContent, isFalse);
    expect(find.text('You left Demo Gym One'), findsOneWidget);
  });

  testWidgets('choosing hide sends the hide request', (tester) async {
    final repository = fake();
    await openLeave(tester, repository: repository);
    await tester.tap(find.text('Ask to hide my content'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Nothing is deleted'), findsWidgets);
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    expect(repository.lastHideContent, isTrue);
  });

  testWidgets('after leaving, Switch gym opens the gym switcher', (
    tester,
  ) async {
    await openLeave(tester, repository: fake());
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Switch gym'));
    await tester.pumpAndSettle();
    expect(find.text('SWITCH GYM'), findsOneWidget);
  });

  testWidgets('leaving with another gym moves the session to it', (
    tester,
  ) async {
    final repository = fake();
    final container = await openLeave(tester, repository: repository);
    expect(container.read(activeGymIdProvider), 'g1');
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    expect(repository.lastWorkspaceId, 'g1');
    expect(container.read(activeGymIdProvider), 'g2');
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.active,
    );
    expect(find.text('You are now in Demo Gym Two (Harbor).'), findsOneWidget);
    // The left gym is gone from the switcher and cannot be opened again.
    await tester.tap(find.widgetWithText(FilledButton, 'Switch gym'));
    await tester.pumpAndSettle();
    expect(find.text('SWITCH GYM'), findsOneWidget);
    expect(find.text('Demo Gym One'), findsNothing);
    expect(find.text('Demo Gym Two (Harbor)'), findsOneWidget);
  });

  testWidgets('a failed switch after leaving is not a failed leave', (
    tester,
  ) async {
    final repository = _SwitchFailing();
    final container = await openLeave(tester, repository: repository);
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    // The leave is reported as done, with the retry, and no leave error.
    expect(find.text('Could not leave the gym. Try again.'), findsNothing);
    expect(
      find.text(
        'You left the gym, but we could not open Demo Gym Two (Harbor) yet.',
      ),
      findsOneWidget,
    );
    expect(container.read(activeGymIdProvider), 'g1');
    // Retrying while it still fails changes nothing; once it works, it lands.
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();
    expect(container.read(activeGymIdProvider), 'g1');
    expect(find.text('Could not switch gyms. Try again.'), findsOneWidget);
    repository.heal = true;
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();
    expect(container.read(activeGymIdProvider), 'g2');
    expect(find.text('You are now in Demo Gym Two (Harbor).'), findsOneWidget);
  });

  testWidgets('the page names the active gym and leaving it lands elsewhere', (
    tester,
  ) async {
    final repository = fake();
    final container = await openLeave(
      tester,
      repository: repository,
      activeGym: 'g2',
    );
    // The member switched to gym two: the page is about gym two.
    expect(find.text('Leave Demo Gym Two (Harbor)?'), findsOneWidget);
    expect(find.text('Leave Demo Gym One?'), findsNothing);
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    expect(repository.lastWorkspaceId, 'g2');
    // It lands on gym one, never back on the gym that was left.
    expect(container.read(activeGymIdProvider), 'g1');
    expect(container.read(leftGymIdsProvider), {'g2'});
    expect(find.text('You left Demo Gym Two (Harbor)'), findsOneWidget);
    expect(find.text('You are now in Demo Gym One.'), findsOneWidget);
  });

  testWidgets('leave the only gym, join another, then leave that one', (
    tester,
  ) async {
    final repository = FakeLeaveGymRepository(
      latency: Duration.zero,
      memberOf: {'g1'},
    );
    final container = await openLeave(tester, repository: repository);
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    expect(container.read(activeGymIdProvider), isNull);
    expect(find.text('JOIN A GYM'), findsOneWidget);

    // Joining sets the active gym again (the fakes are not linked: the leave
    // fake is told about the new membership).
    await tester.enterText(find.byType(TextFormField), 'abc123');
    await tester.tap(find.widgetWithText(FilledButton, 'Find gym'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm and join gym'));
    await tester.pumpAndSettle();
    repository.memberOf.add('g2');
    expect(container.read(activeGymIdProvider), 'g2');
    expect(find.byType(NavigationBar), findsOneWidget);

    // The leave page now names the gym the member is in, not the first one.
    container.read(routerProvider).push(AppRoutes.leaveGym);
    await tester.pumpAndSettle();
    expect(find.text('Leave Demo Gym Two (Harbor)?'), findsOneWidget);
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    expect(repository.lastWorkspaceId, 'g2');
    expect(container.read(activeGymIdProvider), isNull);
    expect(find.text('JOIN A GYM'), findsOneWidget);
  });

  testWidgets('leaving the only gym sends the member to Join a gym', (
    tester,
  ) async {
    final container = await openLeave(
      tester,
      repository: FakeLeaveGymRepository(
        latency: Duration.zero,
        memberOf: {'g1'},
      ),
    );
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    expect(container.read(activeGymIdProvider), isNull);
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.none,
    );
    expect(find.text('JOIN A GYM'), findsOneWidget);
    expect(find.byType(NavigationBar), findsNothing);
  });

  for (final (name, memberOf, landsOn) in [
    ('with another gym', {'g1', 'g2'}, 'g2'),
    ('with no other gym', {'g1'}, null),
  ]) {
    testWidgets('going back during a leave still applies it $name', (
      tester,
    ) async {
      final repository = _SlowLeave(memberOf: memberOf);
      final container = await openLeave(tester, repository: repository);
      await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
      await tester.pumpAndSettle();
      await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
      // The button spins until the answer, so the frames are pumped by hand.
      await tester.pump(const Duration(seconds: 1));
      container.read(routerProvider).pop();
      await tester.pump(const Duration(seconds: 1));
      await tester.pump(const Duration(seconds: 1));
      repository.done.complete();
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
      expect(container.read(leftGymIdsProvider), {'g1'});
      expect(container.read(activeGymIdProvider), landsOn);
      if (landsOn == null) expect(find.text('JOIN A GYM'), findsOneWidget);
    });
  }

  testWidgets('a failed leave shows the error and stays', (tester) async {
    await openLeave(tester, repository: _Failing(failLeave: true));
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
    await tester.pumpAndSettle();
    expect(find.text('Could not leave the gym. Try again.'), findsOneWidget);
    expect(find.text('You left Demo Gym One'), findsNothing);
  });

  testWidgets('a failed load shows the error view with Retry', (tester) async {
    await openLeave(tester, repository: _Failing(failInfo: true));
    expect(find.text('Try again'), findsOneWidget);
  });

  testWidgets('the Arabic page is right-to-left and does not overflow', (
    tester,
  ) async {
    await openLeave(tester, repository: fake(), language: 'ar');
    expect(find.text('مغادرة Demo Gym One؟'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('مغادرة Demo Gym One؟'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });

  for (final (code, message) in [
    (
      'Workspace.SoleAdmin',
      'You are the only admin of this gym. Make someone else an admin before you leave.',
    ),
    (
      'Coach.HasFutureSessions',
      'You still have upcoming sessions as a coach. Change the coach or cancel the sessions first.',
    ),
  ]) {
    testWidgets('$code shows its own message and keeps the member here', (
      tester,
    ) async {
      final container = await openLeave(tester, repository: _Refusing(code));
      await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave'));
      await tester.pumpAndSettle();
      await tester.tap(find.widgetWithText(FilledButton, 'Confirm leave').last);
      await tester.pumpAndSettle();
      expect(find.text(message), findsOneWidget);
      expect(container.read(activeGymIdProvider), 'g1');
    });
  }
}
