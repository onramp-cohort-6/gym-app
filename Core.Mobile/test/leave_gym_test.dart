import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/leave_gym/leave_gym_models.dart';
import 'package:gymhive/features/leave_gym/leave_gym_providers.dart';
import 'package:gymhive/features/leave_gym/leave_gym_repository.dart';
import 'package:material_ui/material_ui.dart';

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
  Future<LeaveGymInfo> currentGym() =>
      failInfo ? throw StateError('offline') : super.currentGym();
}

Future<ProviderContainer> openLeave(
  WidgetTester tester, {
  required LeaveGymRepository repository,
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [leaveGymRepositoryProvider.overrideWithValue(repository)],
  );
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

  testWidgets('leaving the only gym sends the member to Join a gym', (
    tester,
  ) async {
    final container = await openLeave(
      tester,
      repository: FakeLeaveGymRepository(
        latency: Duration.zero,
        isOnlyGym: true,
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
}
