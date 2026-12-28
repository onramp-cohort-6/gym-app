import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_riverpod/misc.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_providers.dart';
import 'package:gymhive/features/gym_directory/gym_directory_providers.dart';
import 'package:gymhive/features/gym_directory/gym_directory_repository.dart';
import 'package:gymhive/features/gym_directory/join_requests_providers.dart';
import 'package:gymhive/features/gym_directory/join_requests_repository.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_models.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_providers.dart';
import 'package:gymhive/features/join_gym/join_gym_providers.dart';
import 'package:gymhive/features/join_gym/join_gym_repository.dart';
import 'package:gymhive/infrastructure/api/account_api.dart';
import 'package:gymhive/infrastructure/api/notifications_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_auth_repository.dart';
import 'support/fake_gym_switcher_repository.dart';
import 'support/fake_join_request_repository.dart';

const _signedOut = SessionState(
  signedIn: false,
  membershipStatus: MembershipStatus.none,
);

const _noGym = SessionState(
  signedIn: true,
  membershipStatus: MembershipStatus.none,
);

FakeJoinRequestRepository _empty() =>
    FakeJoinRequestRepository(latency: Duration.zero);

ApiException _refusal(String code, [int status = 409]) =>
    ApiException(kind: ApiFailureKind.response, status: status, code: code);

/// Refuses every send with [error].
class _Refusing extends FakeJoinRequestRepository {
  _Refusing(this.error) : super(latency: Duration.zero);

  Object? error;

  @override
  Future<JoinRequest> send(String gymId) =>
      error == null ? super.send(gymId) : Future.error(error!);
}

/// The two verification routes; `123456` is the right code.
class _Account implements AccountApi {
  int sent = 0;
  final codes = <String>[];
  ApiException? sendError;

  @override
  Future<void> resendEmailVerification() async {
    if (sendError != null) throw sendError!;
    sent++;
  }

  @override
  Future<void> verifyEmail(String code) async {
    codes.add(code);
    if (code != '123456') {
      throw _refusal('Auth.InvalidVerificationCode', 401);
    }
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

/// Counts how often the switcher's list is read.
class _Gyms extends FakeGymSwitcherRepository {
  _Gyms() : super(latency: Duration.zero);

  int reads = 0;

  @override
  Future<List<GymMembership>> myGyms() {
    reads++;
    return super.myGyms();
  }
}

/// The inbox with what staff decided about two requests.
class _Inbox implements NotificationsApi {
  _Inbox(this.reason);

  final String reason;

  @override
  Future<NotificationPageResponse> inbox({
    InboxFilter filter = InboxFilter.all,
    NotificationType? type,
    int? page,
    int? pageSize,
  }) async => NotificationPageResponse.fromJson({
    'items': [
      _notice(
        'a',
        'Join request update',
        'Your request to join the gym was not approved: $reason',
        0,
      ),
      _notice(
        'b',
        'Welcome to the gym',
        'Your request to join the gym was approved.',
        1,
      ),
    ],
    'totalCount': 2,
    'unreadCount': 0,
    'page': 1,
    'pageSize': 20,
    'totalPages': 1,
  });

  static Map<String, Object?> _notice(
    String id,
    String title,
    String body,
    int type,
  ) => {
    'id': id,
    'notificationId': 'n-$id',
    'title': title,
    'body': body,
    'type': type,
    'icon': null,
    'link': null,
    'metadata': null,
    'isRead': true,
    'readAt': null,
    'isArchived': false,
    'deliveredAt': '20122026 19:30:00',
    'expiresAt': null,
  };

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Future<ProviderContainer> _pump(
  WidgetTester tester, {
  required JoinRequestRepository requests,
  SessionState session = _noGym,
  String? location,
  String language = 'en',
  List<Override> overrides = const [],
}) async {
  tester.view.physicalSize = const Size(400, 2400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final container = ProviderContainer(
    overrides: [
      gymDirectoryRepositoryProvider.overrideWithValue(
        const FakeGymDirectoryRepository(latency: Duration.zero),
      ),
      joinRequestRepositoryProvider.overrideWithValue(requests),
      authRepositoryProvider.overrideWithValue(
        const FakeAuthRepository(latency: Duration.zero),
      ),
      ...overrides,
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  if (session.membershipStatus != MembershipStatus.active) {
    container.read(activeGymIdProvider.notifier).set(null);
  }
  container.read(sessionProvider.notifier).set(session);
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  if (location != null) {
    container.read(routerProvider).go(location);
    await tester.pumpAndSettle();
  }
  return container;
}

String _path(ProviderContainer container) => container
    .read(routerProvider)
    .routerDelegate
    .currentConfiguration
    .last
    .matchedLocation;

Future<void> _tap(WidgetTester tester, Finder finder) async {
  await tester.ensureVisible(finder);
  await tester.pumpAndSettle();
  await tester.tap(finder);
  await tester.pumpAndSettle();
}

Finder _button(String label) => find.widgetWithText(AppButton, label);

Future<void> _back(WidgetTester tester) async {
  await tester.binding.handlePopRoute();
  await tester.pumpAndSettle();
}

Future<void> _signIn(WidgetTester tester) async {
  await tester.enterText(find.byType(TextFormField).at(0), 'member');
  await tester.enterText(find.byType(TextFormField).at(1), 'a-password');
  await _tap(tester, _button('Sign in'));
}

final _profile = AppRoutes.directoryGym('d1');

void main() {
  test('requests and verification need an account but no gym', () {
    for (final path in [AppRoutes.joinRequests, AppRoutes.verifyEmail]) {
      expect(sessionRedirect(_signedOut, path), AppRoutes.welcome);
      for (final status in MembershipStatus.values) {
        final session = SessionState(signedIn: true, membershipStatus: status);
        expect(sessionRedirect(session, path), isNull);
      }
    }
  });

  group('signed out', () {
    Future<ProviderContainer> open(WidgetTester tester) async {
      final container = await _pump(
        tester,
        requests: _empty(),
        session: _signedOut,
        location: AppRoutes.directory,
      );
      await _tap(tester, find.text('Demo Gym'));
      expect(
        find.text('Sign in or create an account to ask to join this gym.'),
        findsOneWidget,
      );
      expect(_button('Create account'), findsOneWidget);
      expect(_button('Request to join'), findsNothing);
      return container;
    }

    testWidgets('signing in comes back to the profile', (tester) async {
      final container = await open(tester);
      await _tap(tester, _button('Sign in'));
      await _signIn(tester);

      expect(_path(container), _profile);
      expect(_button('Request to join'), findsOneWidget);
      // Back still works: under the profile is the member's start page.
      await _back(tester);
      expect(_path(container), AppRoutes.home);
    });

    testWidgets('by way of create account, still comes back', (tester) async {
      final container = await open(tester);
      await _tap(tester, _button('Create account'));
      expect(_path(container), AppRoutes.signUp);
      container.read(routerProvider).pushReplacement(AppRoutes.signIn);
      await tester.pumpAndSettle();
      await _signIn(tester);
      expect(_path(container), _profile);
    });

    testWidgets('backing out of sign-in forgets the profile', (tester) async {
      final container = await open(tester);
      await _tap(tester, _button('Sign in'));
      await _back(tester);
      expect(_path(container), _profile);

      container.read(routerProvider).go(AppRoutes.signIn);
      await tester.pumpAndSettle();
      await _signIn(tester);
      expect(_path(container), AppRoutes.home);
    });
  });

  testWidgets('send, see it waiting beside a code join, and cancel both', (
    tester,
  ) async {
    final requests = FakeJoinRequestRepository(
      latency: Duration.zero,
      requests: [FakeJoinRequestRepository.sampleCodeRequest],
    );
    await _pump(tester, requests: requests, location: _profile);
    await _tap(tester, _button('Request to join'));
    expect(
      find.text('You asked to join this gym. Waiting for staff to approve.'),
      findsOneWidget,
    );
    expect(_button('Request to join'), findsNothing);

    await _tap(tester, _button('My requests'));
    expect(find.text('Demo Gym'), findsOneWidget);
    expect(find.textContaining('Sent from the gym list on'), findsOneWidget);
    expect(find.text('Sent with a join code on Dec 20, 2026'), findsOneWidget);

    await _tap(tester, _button('Cancel request').first);
    await _tap(tester, find.text('Keep it'));
    expect(await requests.mine(), hasLength(2));

    for (var left = 1; left >= 0; left--) {
      await _tap(tester, _button('Cancel request').first);
      await _tap(tester, find.text('Cancel request').last);
      expect(await requests.mine(), hasLength(left));
    }
    expect(find.text('No waiting requests'), findsOneWidget);

    // Back on the profile the gym can be asked again.
    await _back(tester);
    expect(_button('Request to join'), findsOneWidget);
  });

  testWidgets('a request already decided is reported and dropped', (
    tester,
  ) async {
    final requests = FakeJoinRequestRepository(
      latency: Duration.zero,
      requests: [FakeJoinRequestRepository.sampleCodeRequest],
    );
    await _pump(tester, requests: requests, location: AppRoutes.joinRequests);
    await requests.cancel('r-code');
    await _tap(tester, _button('Cancel request'));
    await _tap(tester, find.text('Cancel request').last);

    expect(find.text('This request was not found.'), findsOneWidget);
    expect(find.text('No waiting requests'), findsOneWidget);
  });

  for (final (code, status, message) in [
    ('Gym.AlreadyMember', 409, 'You are already a member of this gym.'),
    (
      'JoinRequest.TooManyOpen',
      409,
      'You already have 3 waiting requests. Cancel one before sending another.',
    ),
    (
      'JoinRequest.TooSoon',
      409,
      'You can ask this gym again 7 days after it declined your request.',
    ),
    ('JoinRequest.RateLimited', 429, 'Too many requests. Try again later.'),
    // A blocked person is told nothing more than this.
    (
      'JoinRequest.Unavailable',
      403,
      "You can't send a request to this gym right now.",
    ),
  ]) {
    testWidgets('$code shows its message', (tester) async {
      await _pump(
        tester,
        requests: _Refusing(_refusal(code, status)),
        location: _profile,
      );
      await _tap(tester, _button('Request to join'));
      expect(find.text(message), findsOneWidget);
      expect(_button('Verify email'), findsNothing);
      expect(find.textContaining('block'), findsNothing);
    });
  }

  testWidgets('an unverified member verifies, then sends', (tester) async {
    final requests = _Refusing(_refusal('JoinRequest.EmailNotVerified', 403));
    final account = _Account();
    final container = await _pump(
      tester,
      requests: requests,
      location: _profile,
      overrides: [accountApiProvider.overrideWithValue(account)],
    );
    await _tap(tester, _button('Request to join'));
    expect(
      find.text('Verify your email before sending a request.'),
      findsOneWidget,
    );

    await _tap(tester, _button('Verify email'));
    expect(account.sent, 0);
    await _tap(tester, _button('Email me a code'));
    expect(account.sent, 1);
    expect(find.text('Check your email for the code.'), findsOneWidget);

    await tester.enterText(find.byType(TextFormField), '123');
    await _tap(tester, _button('Verify'));
    expect(find.text('Enter the 6-digit code.'), findsOneWidget);
    expect(account.codes, isEmpty);

    await tester.enterText(find.byType(TextFormField), '000000');
    await _tap(tester, _button('Verify'));
    expect(
      find.text('That code is wrong or has expired. Ask for a new one.'),
      findsOneWidget,
    );

    requests.error = null;
    await tester.enterText(find.byType(TextFormField), '123456');
    await _tap(tester, _button('Verify'));
    expect(_path(container), _profile);
    expect(account.codes, ['000000', '123456']);

    await _tap(tester, _button('Request to join'));
    expect(_button('Request to join'), findsNothing);
  });

  testWidgets('a code that cannot be sent says why', (tester) async {
    final account = _Account()..sendError = _refusal('Email.ResendTooSoon');
    await _pump(
      tester,
      requests: _empty(),
      location: AppRoutes.verifyEmail,
      overrides: [accountApiProvider.overrideWithValue(account)],
    );
    await _tap(tester, _button('Email me a code'));
    expect(
      find.text('Wait a moment before asking for another code.'),
      findsOneWidget,
    );
  });

  testWidgets('in Arabic', (tester) async {
    await _pump(
      tester,
      requests: _Refusing(_refusal('JoinRequest.Unavailable', 403)),
      location: _profile,
      language: 'ar',
    );
    await _tap(tester, _button('طلب الانضمام'));
    expect(
      find.text('لا يمكنك إرسال طلب إلى هذا النادي حالياً.'),
      findsOneWidget,
    );
    await _tap(tester, _button('طلباتي'));
    expect(find.text('لا توجد طلبات قيد الانتظار'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('the waiting screen opens the requests', (tester) async {
    await _pump(
      tester,
      requests: _empty(),
      session: const SessionState(
        signedIn: true,
        membershipStatus: MembershipStatus.pending,
      ),
    );
    await _tap(tester, find.text('My requests'));
    expect(find.text('No waiting requests'), findsOneWidget);
  });

  testWidgets('cancelling the awaited code join leaves the waiting screen', (
    tester,
  ) async {
    final requests = FakeJoinRequestRepository(
      latency: Duration.zero,
      requests: [FakeJoinRequestRepository.sampleCodeRequest],
    );
    final container = await _pump(
      tester,
      requests: requests,
      overrides: [
        joinGymRepositoryProvider.overrideWithValue(
          const FakeJoinGymRepository(latency: Duration.zero),
        ),
      ],
    );
    await tester.enterText(find.byType(TextFormField), 'APPROVE');
    await _tap(tester, _button('Find gym'));
    await _tap(tester, _button('Request to join'));
    expect(_path(container), AppRoutes.joinGymPending);
    expect(container.read(pendingGymProvider)?.gymId, 'g4');

    await _tap(tester, find.text('My requests'));
    await _tap(tester, _button('Cancel request'));
    await _tap(tester, find.text('Cancel request').last);
    expect(container.read(pendingGymProvider), isNull);
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.none,
    );

    await _back(tester);
    expect(_path(container), AppRoutes.joinGym);
  });

  testWidgets('cancelling another gym keeps the waiting screen', (
    tester,
  ) async {
    final requests = FakeJoinRequestRepository(
      latency: Duration.zero,
      requests: [FakeJoinRequestRepository.sampleCodeRequest],
    );
    final container = await _pump(
      tester,
      requests: requests,
      session: const SessionState(
        signedIn: true,
        membershipStatus: MembershipStatus.pending,
      ),
    );
    container
        .read(pendingGymProvider.notifier)
        .set(const PendingGym(gymId: 'other', name: 'Other Gym'));
    await _tap(tester, find.text('My requests'));
    await _tap(tester, _button('Cancel request'));
    await _tap(tester, find.text('Cancel request').last);

    expect(container.read(pendingGymProvider)?.gymId, 'other');
    expect(
      container.read(sessionProvider).membershipStatus,
      MembershipStatus.pending,
    );
  });

  testWidgets('the switcher is read again after a send and a cancel', (
    tester,
  ) async {
    final gyms = _Gyms();
    final container = await _pump(
      tester,
      requests: _empty(),
      session: const SessionState(
        signedIn: true,
        membershipStatus: MembershipStatus.active,
      ),
      overrides: [gymSwitcherRepositoryProvider.overrideWithValue(gyms)],
    );
    // Kept alive, as the switcher page is under a page opened from it.
    final subscription = container.listen(myGymsProvider, (_, _) {});
    addTearDown(subscription.close);
    await tester.pumpAndSettle();
    expect(gyms.reads, 1);

    container.read(routerProvider).go(_profile);
    await tester.pumpAndSettle();
    await _tap(tester, _button('Request to join'));
    expect(gyms.reads, 2);

    await _tap(tester, _button('My requests'));
    await _tap(tester, _button('Cancel request'));
    await _tap(tester, find.text('Cancel request').last);
    expect(gyms.reads, 3);
  });

  group('a member with no gym reads what staff decided', () {
    // The longest reason staff can write (200 characters).
    final reason =
        'The class is full this month. ' * 6 + 'Come in January.....';

    for (final status in [MembershipStatus.none, MembershipStatus.pending]) {
      for (final (language, link) in [
        ('en', 'Notifications'),
        ('ar', 'الإشعارات'),
      ]) {
        testWidgets('${status.name}, $language', (tester) async {
          final container = await _pump(
            tester,
            requests: _empty(),
            session: SessionState(signedIn: true, membershipStatus: status),
            language: language,
            overrides: [
              notificationsApiProvider.overrideWithValue(_Inbox(reason)),
            ],
          );
          tester.view.physicalSize = const Size(320, 900);
          await _tap(tester, find.text(link));
          expect(_path(container), AppRoutes.notices);
          expect(find.text('Join request update'), findsOneWidget);
          final body = find.text(
            'Your request to join the gym was not approved: $reason',
          );
          expect(body, findsOneWidget);
          expect(tester.widget<Text>(body).maxLines, isNull);
          expect(find.text('Welcome to the gym'), findsOneWidget);
          expect(
            find.text('Your request to join the gym was approved.'),
            findsOneWidget,
          );
          expect(tester.takeException(), isNull);
        });
      }
    }
  });
}
