import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/gym_directory/join_requests_providers.dart';
import 'package:gymhive/features/gym_directory/join_requests_repository.dart';
import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/features/join_gym/join_gym_providers.dart';
import 'package:gymhive/features/join_gym/join_gym_repository.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_join_gym_repository.dart';
import 'support/fake_join_request_repository.dart';

/// Pumps the app for a signed-in member who has no gym yet.
Future<ProviderContainer> pumpNoGym(
  WidgetTester tester, {
  String language = 'en',
  MembershipStatus status = MembershipStatus.none,
  JoinGymRepository? repository,
  bool approvalCheck = true,
  JoinRequestRepository? requests,
}) async {
  final container = ProviderContainer(
    overrides: [
      approvalCheckAvailableProvider.overrideWithValue(approvalCheck),
      joinRequestRepositoryProvider.overrideWithValue(
        requests ?? FakeJoinRequestRepository(latency: Duration.zero),
      ),
      joinGymRepositoryProvider.overrideWithValue(
        repository ?? FakeJoinGymRepository(latency: Duration.zero),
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

/// Looks the code up and stops at the preview (or at the error).
Future<void> findGym(WidgetTester tester, String code) async {
  await tester.enterText(find.byType(TextFormField), code);
  await tester.tap(find.widgetWithText(FilledButton, 'Find gym'));
  await tester.pumpAndSettle();
}

/// Looks the code up and, when the gym is shown, confirms it.
Future<void> joinWith(WidgetTester tester, String code) async {
  await findGym(tester, code);
  final confirm = find.textContaining(RegExp('^Confirm and'));
  if (confirm.evaluate().isEmpty) return;
  await tester.tap(confirm);
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('a member with no gym lands on Join a gym', (tester) async {
    await pumpNoGym(tester);
    expect(find.text('JOIN A GYM'), findsOneWidget);
    expect(find.text('Gym join code'), findsOneWidget);
  });

  testWidgets('an empty code is refused and nothing is sent', (tester) async {
    final repository = FakeJoinGymRepository(latency: Duration.zero);
    await pumpNoGym(tester, repository: repository);
    await tester.tap(find.widgetWithText(FilledButton, 'Find gym'));
    await tester.pumpAndSettle();
    expect(find.text('This field is required.'), findsOneWidget);
    expect(repository.joined, isEmpty);
  });

  testWidgets('the button shows a spinner while the join runs', (tester) async {
    await pumpNoGym(
      tester,
      repository: FakeJoinGymRepository(
        latency: const Duration(milliseconds: 400),
      ),
    );
    await tester.enterText(find.byType(TextFormField), 'ABC123');
    await tester.tap(find.widgetWithText(FilledButton, 'Find gym'));
    await tester.pump(const Duration(milliseconds: 100));
    expect(find.byType(CircularProgressIndicator), findsOneWidget);
    await tester.pumpAndSettle();
    await tester.tap(find.textContaining(RegExp('^Confirm and')));
    await tester.pump(const Duration(milliseconds: 100));
    expect(find.byType(CircularProgressIndicator), findsOneWidget);
    await tester.pumpAndSettle();
  });

  /// A code shows the gym first; nothing is joined until the member confirms.
  testWidgets('a code shows the gym and joins nothing until confirmed', (
    tester,
  ) async {
    final repository = FakeJoinGymRepository(latency: Duration.zero);
    await pumpNoGym(tester, repository: repository);
    await findGym(tester, 'abc123');
    expect(find.text('Foundry Athletic'), findsOneWidget);
    expect(find.text('420 Harbor Rd, District 4'), findsOneWidget);
    expect(repository.previewed, ['ABC123']);
    expect(repository.joined, isEmpty);
    await tester.tap(find.text('Confirm and join gym'));
    await tester.pumpAndSettle();
    expect(repository.joined, ['ABC123']);
  });

  /// Going back to the code field joins nothing.
  testWidgets('changing the code drops the gym and joins nothing', (
    tester,
  ) async {
    final repository = FakeJoinGymRepository(latency: Duration.zero);
    await pumpNoGym(tester, repository: repository);
    await findGym(tester, 'abc123');
    await tester.enterText(find.byType(TextFormField), 'ABC12');
    await tester.pump();
    expect(find.text('Foundry Athletic'), findsNothing);
    expect(repository.joined, isEmpty);
  });

  testWidgets('typing while the join runs keeps the gym and the spinner', (
    tester,
  ) async {
    await pumpNoGym(
      tester,
      repository: FakeJoinGymRepository(
        latency: const Duration(milliseconds: 400),
      ),
    );
    await findGym(tester, 'abc123');
    await tester.tap(find.text('Confirm and join gym'));
    await tester.pump(const Duration(milliseconds: 100));
    await tester.enterText(find.byType(TextFormField), 'ABC12');
    await tester.pump();
    expect(find.text('Foundry Athletic'), findsOneWidget);
    expect(find.byType(CircularProgressIndicator), findsOneWidget);
    await tester.pumpAndSettle();
  });

  /// A gym where staff approve says so before the member sends the request.
  testWidgets('a gym that needs approval says so on the preview', (
    tester,
  ) async {
    await pumpNoGym(tester);
    await findGym(tester, 'approve');
    expect(find.textContaining('Staff approve new members'), findsOneWidget);
    expect(find.text('Confirm and send request'), findsOneWidget);
  });

  /// Arabic: the gym is shown with Arabic labels and the screen mirrors.
  testWidgets('the preview shows in Arabic', (tester) async {
    await pumpNoGym(tester, language: 'ar');
    await tester.enterText(find.byType(TextFormField), 'ABC123');
    await tester.tap(find.text('البحث عن النادي'));
    await tester.pumpAndSettle();
    expect(find.text('تأكيد والانضمام إلى النادي'), findsOneWidget);
    expect(find.text('Foundry Athletic'), findsOneWidget);
  });

  testWidgets('an invalid code shows the error and keeps the field', (
    tester,
  ) async {
    await pumpNoGym(tester);
    await joinWith(tester, 'wrong');
    expect(
      find.textContaining('Invalid or inactive join code'),
      findsOneWidget,
    );
    expect(find.byType(TextFormField), findsOneWidget);
  });

  testWidgets('a gym the member already belongs to says so', (tester) async {
    final repository = FakeJoinGymRepository(latency: Duration.zero);
    await pumpNoGym(tester, repository: repository);
    await joinWith(tester, 'member');
    expect(find.text('You are already a member of this gym.'), findsOneWidget);
    // The lookup cannot tell an active member from a waiting one: the join is asked too.
    expect(repository.joined, ['MEMBER']);
  });

  /// The lookup says "already a member" to someone waiting for approval; the join says pending.
  testWidgets(
    'entering the code again while waiting shows the waiting screen',
    (tester) async {
      final repository = FakeJoinGymRepository(latency: Duration.zero);
      final container = await pumpNoGym(tester, repository: repository);
      await findGym(tester, 'waiting');
      expect(repository.joined, ['WAITING']);
      expect(
        container.read(sessionProvider).membershipStatus,
        MembershipStatus.pending,
      );
      expect(find.text('WAITING FOR STAFF APPROVAL'), findsOneWidget);
      expect(find.textContaining('already a member'), findsNothing);
    },
  );

  testWidgets('no other lookup failure calls the join', (tester) async {
    final repository = FakeJoinGymRepository(latency: Duration.zero);
    await pumpNoGym(tester, repository: repository);
    for (final code in ['wrong', 'denied', 'limit', 'offline']) {
      await findGym(tester, code);
    }
    expect(repository.previewed, ['WRONG', 'DENIED', 'LIMIT', 'OFFLINE']);
    expect(repository.joined, isEmpty);
  });

  testWidgets('a refused account and a rate limit have their own messages', (
    tester,
  ) async {
    await pumpNoGym(tester);
    await joinWith(tester, 'denied');
    expect(find.text('This account cannot join a gym.'), findsOneWidget);
    await joinWith(tester, 'limit');
    expect(find.textContaining('Too many tries'), findsOneWidget);
  });

  testWidgets('an active join switches to the new gym and opens Home', (
    tester,
  ) async {
    final repository = FakeJoinGymRepository(latency: Duration.zero);
    final container = await pumpNoGym(tester, repository: repository);
    await joinWith(tester, 'abc123');
    expect(repository.joined, ['ABC123']);
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.active,
    );
    expect(find.byType(NavigationBar), findsOneWidget);
    expect(container.read(activeGymIdProvider), 'g2');
  });

  testWidgets('joining a gym the member left lists it again', (tester) async {
    final container = await pumpNoGym(tester);
    container.read(leftGymIdsProvider.notifier).add('g2');
    await joinWith(tester, 'abc123');
    expect(container.read(leftGymIdsProvider), isNot(contains('g2')));
    expect(container.read(activeGymIdProvider), 'g2');
  });

  testWidgets('a join whose switch fails offers to open the gym again', (
    tester,
  ) async {
    final repository = FakeJoinGymRepository(latency: Duration.zero)
      ..openFails = true;
    final container = await pumpNoGym(tester, repository: repository);
    await joinWith(tester, 'noopen');
    // Nothing about the session changed.
    expect(container.read(activeGymIdProvider), isNull);
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.none,
    );
    expect(find.textContaining('could not open it'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Open the gym'));
    await tester.pumpAndSettle();
    expect(container.read(activeGymIdProvider), isNull);
    expect(find.textContaining('could not open it'), findsOneWidget);

    repository.openFails = false;
    await tester.tap(find.widgetWithText(FilledButton, 'Open the gym'));
    await tester.pumpAndSettle();
    expect(container.read(activeGymIdProvider), 'g2');
    expect(find.byType(NavigationBar), findsOneWidget);
  });

  testWidgets('a pending answer shows the waiting screen and does not switch', (
    tester,
  ) async {
    final container = await pumpNoGym(tester);
    await joinWith(tester, 'approve');
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.pending,
    );
    expect(container.read(activeGymIdProvider), isNull);
    expect(find.text('WAITING FOR STAFF APPROVAL'), findsOneWidget);
    expect(find.text('Your request was sent'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Check status'));
    await tester.pumpAndSettle();
    expect(
      find.text('Not approved yet. We will let you know.'),
      findsOneWidget,
    );
  });

  testWidgets('the waiting screen loads the gym name when none is in memory', (
    tester,
  ) async {
    // After a restart the session says pending but nothing is in memory.
    await pumpNoGym(
      tester,
      status: MembershipStatus.pending,
      requests: FakeJoinRequestRepository(
        latency: Duration.zero,
        requests: [FakeJoinRequestRepository.sampleCodeRequest],
      ),
    );
    expect(find.text('Demo Gym (approval)'), findsWidgets);
    expect(
      find.textContaining('Staff at Demo Gym (approval) will review'),
      findsOneWidget,
    );
  });

  testWidgets('the waiting screen still shows when the name cannot load', (
    tester,
  ) async {
    await pumpNoGym(tester, status: MembershipStatus.pending);
    expect(find.text('Your request was sent'), findsOneWidget);
    expect(find.text('Demo Gym (approval)'), findsNothing);
  });

  testWidgets('the code is upper-cased and the allowed characters are named', (
    tester,
  ) async {
    final repository = FakeJoinGymRepository(latency: Duration.zero);
    await pumpNoGym(tester, repository: repository);
    expect(
      find.text('Letters A to Z, numbers 0 to 9 and hyphens.'),
      findsOneWidget,
    );
    await joinWith(tester, 'abc123');
    expect(repository.joined, ['ABC123']);
  });

  testWidgets('no status button while the status cannot be read', (
    tester,
  ) async {
    await pumpNoGym(tester, approvalCheck: false);
    await joinWith(tester, 'approve');
    expect(find.text('WAITING FOR STAFF APPROVAL'), findsOneWidget);
    expect(find.widgetWithText(FilledButton, 'Check status'), findsNothing);
  });

  testWidgets('a member who has a gym keeps it while a second gym reviews', (
    tester,
  ) async {
    final container = await pumpNoGym(tester);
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
    container.read(routerProvider).push(AppRoutes.joinGym);
    await tester.pumpAndSettle();
    await joinWith(tester, 'approve');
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
    expect(container.read(pendingGymProvider)?.gymId, 'g4');
    // The member keeps the gym they are in.
    expect(container.read(activeGymIdProvider), 'g1');
  });

  testWidgets('an approved request opens the app', (tester) async {
    final container = await pumpNoGym(
      tester,
      repository: FakeJoinGymRepository(
        latency: Duration.zero,
        status: RequestStatus.approved,
      ),
    );
    await joinWith(tester, 'approve');
    await tester.tap(find.widgetWithText(FilledButton, 'Check status'));
    await tester.pumpAndSettle();
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.active,
    );
    expect(container.read(pendingGymProvider), isNull);
    // The approved gym (g4, the one that waited) is now the active one.
    expect(container.read(activeGymIdProvider), 'g4');
  });

  testWidgets('a rejected request says so and offers another gym', (
    tester,
  ) async {
    final container = await pumpNoGym(
      tester,
      repository: FakeJoinGymRepository(
        latency: Duration.zero,
        status: RequestStatus.rejected,
      ),
    );
    await joinWith(tester, 'approve');
    await tester.tap(find.widgetWithText(FilledButton, 'Check status'));
    await tester.pumpAndSettle();
    expect(find.text('Your request was declined'), findsOneWidget);
    expect(find.widgetWithText(FilledButton, 'Check status'), findsNothing);

    await tester.tap(find.widgetWithText(FilledButton, 'Join another gym'));
    await tester.pumpAndSettle();
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.none,
    );
    expect(find.text('JOIN A GYM'), findsOneWidget);
  });

  testWidgets('the waiting screen is right-to-left in Arabic', (tester) async {
    await pumpNoGym(tester, language: 'ar', status: MembershipStatus.pending);
    expect(find.text('تم إرسال طلبك'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('تم إرسال طلبك'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });

  testWidgets('the Arabic page is right-to-left, with its own errors', (
    tester,
  ) async {
    await pumpNoGym(tester, language: 'ar');
    expect(find.text('البحث عن النادي'), findsOneWidget);
    await tester.enterText(find.byType(TextFormField), 'denied');
    await tester.tap(find.byType(FilledButton));
    await tester.pumpAndSettle();
    expect(find.text('لا يمكن لهذا الحساب الانضمام إلى نادٍ.'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.byType(TextFormField))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
