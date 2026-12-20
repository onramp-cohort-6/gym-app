import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/join_gym/join_gym_providers.dart';
import 'package:gymhive/features/join_gym/join_gym_repository.dart';
import 'package:material_ui/material_ui.dart';

/// Pumps the app for a signed-in member who has no gym yet.
Future<ProviderContainer> pumpNoGym(
  WidgetTester tester, {
  String language = 'en',
  MembershipStatus status = MembershipStatus.none,
}) async {
  final container = ProviderContainer(
    overrides: [
      joinGymRepositoryProvider.overrideWithValue(
        const FakeJoinGymRepository(latency: Duration.zero),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  // A member with no gym has no active gym either.
  if (status != MembershipStatus.active) {
    container.read(activeGymIdProvider.notifier).set(null);
  }
  container
      .read(sessionProvider.notifier)
      .set(SessionState(signedIn: true, membershipStatus: status));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  return container;
}

Future<void> findGym(WidgetTester tester, String code) async {
  await tester.enterText(find.byType(TextFormField), code);
  await tester.tap(find.widgetWithText(FilledButton, 'Find gym'));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('a member with no gym lands on Join a gym', (tester) async {
    await pumpNoGym(tester);
    expect(find.text('JOIN A GYM'), findsOneWidget);
    expect(find.text('Gym join code'), findsOneWidget);
  });

  testWidgets('an empty code is refused', (tester) async {
    await pumpNoGym(tester);
    await tester.tap(find.widgetWithText(FilledButton, 'Find gym'));
    await tester.pumpAndSettle();
    expect(find.text('This field is required.'), findsOneWidget);
  });

  testWidgets('the button shows a spinner while the gym is found', (
    tester,
  ) async {
    final container = ProviderContainer(
      overrides: [
        joinGymRepositoryProvider.overrideWithValue(
          const FakeJoinGymRepository(latency: Duration(milliseconds: 400)),
        ),
      ],
    );
    addTearDown(container.dispose);
    container
        .read(sessionProvider.notifier)
        .set(
          const SessionState(
            signedIn: true,
            membershipStatus: MembershipStatus.none,
          ),
        );
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextFormField), 'ABC123');
    await tester.tap(find.widgetWithText(FilledButton, 'Find gym'));
    await tester.pump(const Duration(milliseconds: 100));
    expect(find.byType(CircularProgressIndicator), findsOneWidget);
    await tester.pumpAndSettle();
  });

  testWidgets('an invalid code shows the error and keeps the field', (
    tester,
  ) async {
    await pumpNoGym(tester);
    await findGym(tester, 'wrong');
    expect(
      find.textContaining('Invalid or inactive join code'),
      findsOneWidget,
    );
    expect(find.byType(TextFormField), findsOneWidget);
  });

  testWidgets('a gym the member already belongs to says so', (tester) async {
    await pumpNoGym(tester);
    await findGym(tester, 'member');
    expect(find.text('You are already a member of this gym.'), findsOneWidget);
  });

  testWidgets('a gym without approval: preview, confirm, Home', (tester) async {
    final container = await pumpNoGym(tester);
    await findGym(tester, 'abc123');
    expect(find.text('Demo Gym'), findsOneWidget);
    expect(find.text('Club found'), findsOneWidget);
    expect(find.text('Staff will review your request.'), findsNothing);
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm and join gym'));
    await tester.pumpAndSettle();
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.active,
    );
    expect(find.byType(NavigationBar), findsOneWidget);
    // A member with no gym gets the joined gym as the active one.
    expect(container.read(activeGymIdProvider), 'g2');
  });

  testWidgets('joining a gym the member left lists it again', (tester) async {
    final container = await pumpNoGym(tester);
    container.read(leftGymIdsProvider.notifier).add('g2');
    await findGym(tester, 'abc123');
    await tester.tap(find.widgetWithText(FilledButton, 'Confirm and join gym'));
    await tester.pumpAndSettle();
    expect(container.read(leftGymIdsProvider), isNot(contains('g2')));
    expect(container.read(activeGymIdProvider), 'g2');
  });

  testWidgets('a gym with approval: the preview warns, then waits', (
    tester,
  ) async {
    final container = await pumpNoGym(tester);
    await findGym(tester, 'approve');
    expect(find.text('Staff will review your request.'), findsOneWidget);
    expect(
      find.widgetWithText(FilledButton, 'Confirm and join gym'),
      findsNothing,
    );
    await tester.tap(find.widgetWithText(FilledButton, 'Request to join'));
    await tester.pumpAndSettle();
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.pending,
    );
    expect(find.text('WAITING FOR STAFF APPROVAL'), findsOneWidget);
    expect(find.text('Your request was sent'), findsOneWidget);
    expect(find.textContaining('Staff at Demo Gym (approval)'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Check status'));
    await tester.pumpAndSettle();
    expect(
      find.text('Not approved yet. We will let you know.'),
      findsOneWidget,
    );
  });

  testWidgets('a member who has a gym keeps it while a second gym reviews', (
    tester,
  ) async {
    final container = await pumpNoGym(tester);
    await findGym(tester, 'approve');
    // The member already belongs to a gym: only the first gym is active.
    container
        .read(sessionProvider.notifier)
        .set(
          const SessionState(
            signedIn: true,
            membershipStatus: MembershipStatus.active,
          ),
        );
    container.read(activeGymIdProvider.notifier).set('g1');
    await tester.tap(find.widgetWithText(FilledButton, 'Request to join'));
    await tester.pumpAndSettle();
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.active,
    );
    expect(find.text('WAITING FOR STAFF APPROVAL'), findsNothing);
    expect(find.byType(NavigationBar), findsOneWidget);
    expect(
      find.textContaining('shows as Pending in your gyms'),
      findsOneWidget,
    );
    expect(container.read(pendingGymProvider), 'Demo Gym (approval)');
    // The member keeps the gym they are in.
    expect(container.read(activeGymIdProvider), 'g1');
  });

  testWidgets('Use a different code goes back to the field', (tester) async {
    await pumpNoGym(tester);
    await findGym(tester, 'abc123');
    await tester.tap(find.widgetWithText(FilledButton, 'Use a different code'));
    await tester.pumpAndSettle();
    expect(find.byType(TextFormField), findsOneWidget);
  });

  testWidgets('the Arabic page is right-to-left and does not overflow', (
    tester,
  ) async {
    await pumpNoGym(tester, language: 'ar');
    await tester.enterText(find.byType(TextFormField), 'approve');
    await tester.tap(find.byType(FilledButton));
    await tester.pumpAndSettle();
    expect(find.text('طلب الانضمام'), findsOneWidget);
    expect(find.text('سيراجع فريق النادي طلبك.'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('طلب الانضمام'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
