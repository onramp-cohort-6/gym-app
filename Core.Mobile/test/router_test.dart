import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:material_ui/material_ui.dart';

class Harness {
  Harness(this.container);
  final ProviderContainer container;
  GoRouter get router => container.read(routerProvider);
  void session(SessionState state) =>
      container.read(sessionProvider.notifier).set(state);
}

Future<Harness> pumpApp(WidgetTester tester) async {
  final container = ProviderContainer();
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(const Locale('en'));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  return Harness(container);
}

// AppTopBar shows its title in capitals.
Finder title(String label) => find.descendant(
  of: find.byType(AppBar),
  matching: find.text(label.toUpperCase()),
);

int selectedTab(WidgetTester tester) =>
    tester.widget<NavigationBar>(find.byType(NavigationBar)).selectedIndex;

// The scan results that the check-in result pages need in `extra`.
final scanResults = <String, CheckInOutcome>{
  AppRoutes.checkInSuccess: CheckInAccepted(
    CheckInResult(
      id: 'c1',
      checkedInAt: DateTime.utc(2026, 12, 20, 8),
      localDate: DateTime(2026, 12, 20),
      pointsEarned: 50,
      breakdown: const [],
      balance: 50,
      weekVisits: 1,
      weekTarget: 3,
      streakWeeks: 0,
      newBadges: const [],
    ),
  ),
  AppRoutes.checkInRefused: const CheckInRefused(CheckInRefusal.tooFar),
};

Future<void> go(
  WidgetTester tester,
  Harness h,
  String location, {
  Object? extra,
}) async {
  h.router.go(location, extra: extra);
  await tester.pumpAndSettle();
}

Future<bool> back(WidgetTester tester) async {
  final handled = await tester.binding.handlePopRoute();
  await tester.pumpAndSettle();
  return handled;
}

SessionState session(MembershipStatus status, {bool signedIn = true}) =>
    SessionState(signedIn: signedIn, membershipStatus: status);

void main() {
  group('every screen has a route', () {
    // path, English screen name, id the page must show (or null).
    final cases = <(String, String, String?)>[
      (AppRoutes.post('p1'), 'Post', 'p1'),
      (AppRoutes.notifications, 'Notifications', null),
      (AppRoutes.challenges, 'Challenges', null),
      (AppRoutes.challenge('c1'), 'Challenge', 'c1'),
      (AppRoutes.leaderboard, 'Leaderboard', null),
      (AppRoutes.services, 'Services', null),
      (AppRoutes.service('s1'), 'Service', null),
      (AppRoutes.bookService('s1'), 'Book a session', null),
      (AppRoutes.shop, 'Gym shop', null),
      (AppRoutes.shopItem('i1'), 'Product', null),
      (AppRoutes.reserveShopItem('i1'), 'Reserve a product', 'i1'),
      (AppRoutes.assistant, 'Gym assistant', null),
      (AppRoutes.assistantChat('a1'), 'Gym assistant', null),
      (AppRoutes.assistantSources('a1', messageId: 'm1'), 'Sources', null),
      (AppRoutes.assistantEscalation('a1', messageId: 'm1'), 'Ask staff', null),
      (AppRoutes.coach, 'AI coach', null),
      (AppRoutes.coachPlan('cp1'), 'Coach plan', 'cp1'),
      (AppRoutes.coachBookings, 'Booking requests', null),
      (AppRoutes.buddies, 'Training buddy suggestions', null),
      (AppRoutes.checkInSuccess, 'Checked in', null),
      (AppRoutes.checkInRefused, 'Check-in refused', null),
      (AppRoutes.generalChannel, '# General', null),
      (AppRoutes.directChat('d1'), 'Chat', 'd1'),
      (AppRoutes.partners, 'Find training partners', null),
      (AppRoutes.partnerRequests, 'Partner requests', null),
      (AppRoutes.partnership('pt1'), 'My partnership', 'pt1'),
      (AppRoutes.points, 'Points and level', null),
      (AppRoutes.pointsHistory, 'Points history', null),
      (AppRoutes.badges, 'Badges', null),
      (AppRoutes.bookings, 'My bookings', null),
      (AppRoutes.booking('b1'), 'My bookings', null),
      (AppRoutes.reservations, 'My reservations', null),
      (AppRoutes.editProfile, 'Edit profile', null),
      (AppRoutes.settings, 'Settings', null),
      (AppRoutes.privacy, 'Privacy and preferences', null),
      (AppRoutes.security, 'Account and security', null),
      (AppRoutes.leaveGym, 'Leave gym', null),
      (AppRoutes.membership, 'Membership', null),
      (AppRoutes.staff, 'Staff shortcuts', null),
      (AppRoutes.invite, 'Invite a friend', null),
      (AppRoutes.joinGym, 'Join a gym', null),
      (AppRoutes.gymSwitcher, 'Switch gym', null),
      (AppRoutes.createContent, 'Create', null),
      (AppRoutes.mediaUpload, 'Upload', null),
      (AppRoutes.reel('p1'), 'Reels', 'p1'),
      (AppRoutes.story('p1'), 'Story', 'p1'),
      (AppRoutes.storyViewers('p1'), 'Story viewers', 'p1'),
      (AppRoutes.reportContent(type: 'post', targetId: 'p1'), 'Report', null),
      (AppRoutes.member('u1'), 'Member', 'u1'),
      (AppRoutes.trainTogether('u1'), 'Train together', 'u1'),
    ];

    for (final (path, name, id) in cases) {
      testWidgets('$path builds $name', (tester) async {
        final h = await pumpApp(tester);
        await go(tester, h, path, extra: scanResults[path]);
        expect(title(name), findsOneWidget);
        if (id != null) expect(find.textContaining(id), findsWidgets);
      });
    }

    testWidgets('the pre-app screens build while signed out', (tester) async {
      final h = await pumpApp(tester);
      h.session(session(MembershipStatus.none, signedIn: false));
      await tester.pumpAndSettle();
      for (final (path, name) in [
        (AppRoutes.signIn, 'Sign in'),
        (AppRoutes.signUp, 'Create account'),
        (AppRoutes.forgotPassword, 'Forgot password'),
      ]) {
        await go(tester, h, path);
        expect(title(name), findsOneWidget, reason: path);
      }
      // The welcome page has no top bar: the brand stands in for the title.
      await go(tester, h, AppRoutes.welcome);
      expect(find.text('GYMHIVE'), findsOneWidget);
    });

    testWidgets('the pending screen builds while approval is pending', (
      tester,
    ) async {
      final h = await pumpApp(tester);
      h.session(session(MembershipStatus.pending));
      await tester.pumpAndSettle();
      expect(title('Waiting for staff approval'), findsOneWidget);
    });
  });

  group('check-in results', () {
    for (final path in scanResults.keys) {
      testWidgets('$path without a result redirects to /check-in', (
        tester,
      ) async {
        final h = await pumpApp(tester);
        await go(tester, h, path);
        expect(h.router.state.uri.path, AppRoutes.checkIn);
        expect(title('Check-in'), findsOneWidget);
        expect(selectedTab(tester), 2);
      });

      testWidgets('$path with a result stays', (tester) async {
        final h = await pumpApp(tester);
        await go(tester, h, path, extra: scanResults[path]);
        expect(h.router.state.uri.path, path);
      });
    }

    testWidgets('a refusal never opens the success page', (tester) async {
      final h = await pumpApp(tester);
      await go(
        tester,
        h,
        AppRoutes.checkInSuccess,
        extra: scanResults[AppRoutes.checkInRefused],
      );
      expect(h.router.state.uri.path, AppRoutes.checkIn);
    });
  });

  group('tab pages open on their own tab', () {
    final cases = <(String, int)>[
      (AppRoutes.post('p1'), 0),
      (AppRoutes.challenges, 1),
      (AppRoutes.checkInSuccess, 2),
      (AppRoutes.generalChannel, 3),
      (AppRoutes.points, 4),
    ];
    for (final (path, tabIndex) in cases) {
      testWidgets('$path is on tab $tabIndex', (tester) async {
        final h = await pumpApp(tester);
        await go(tester, h, path, extra: scanResults[path]);
        expect(selectedTab(tester), tabIndex);
      });
    }
  });

  group('deep links', () {
    testWidgets('gymhive://app/bookings/{id} opens the booking', (
      tester,
    ) async {
      final h = await pumpApp(tester);
      await go(tester, h, '/bookings/b-42');
      expect(title('My bookings'), findsOneWidget);
      expect(selectedTab(tester), 4);
    });

    testWidgets('gymhive://app/posts/{id} opens the post', (tester) async {
      final h = await pumpApp(tester);
      await go(tester, h, '/posts/p-7');
      expect(title('Post'), findsOneWidget);
      expect(find.textContaining('p-7'), findsWidgets);
      expect(selectedTab(tester), 0);
    });

    testWidgets('a link sent by Android reaches the router', (tester) async {
      await pumpApp(tester);
      const codec = JSONMethodCodec();
      await tester.binding.defaultBinaryMessenger.handlePlatformMessage(
        'flutter/navigation',
        codec.encodeMethodCall(
          const MethodCall('pushRouteInformation', {
            'location': 'gymhive://app/bookings/b-42',
          }),
        ),
        (_) {},
      );
      await tester.pumpAndSettle();
      expect(title('My bookings'), findsOneWidget);
    });

    testWidgets('after a link, back goes up the tab and then to Home', (
      tester,
    ) async {
      final h = await pumpApp(tester);
      await go(tester, h, '/bookings/b-42');
      await back(tester);
      expect(title('My bookings'), findsOneWidget);
      expect(find.textContaining('b-42'), findsNothing);
      await back(tester);
      expect(title('Profile'), findsOneWidget);
      await back(tester);
      expect(title('Home'), findsOneWidget);
    });
  });

  group('Android back', () {
    testWidgets('a detail page returns to its tab root', (tester) async {
      final h = await pumpApp(tester);
      await go(tester, h, AppRoutes.profile);
      await go(tester, h, AppRoutes.points);
      expect(title('Points and level'), findsOneWidget);
      await back(tester);
      expect(title('Profile'), findsOneWidget);
      expect(selectedTab(tester), 4);
    });

    testWidgets('a tab root other than Home goes to Home', (tester) async {
      final h = await pumpApp(tester);
      for (final path in [
        AppRoutes.explore,
        AppRoutes.checkIn,
        AppRoutes.chats,
        AppRoutes.profile,
      ]) {
        await go(tester, h, path);
        await back(tester);
        expect(title('Home'), findsOneWidget, reason: path);
        expect(selectedTab(tester), 0);
      }
    });

    testWidgets('Home exits the app', (tester) async {
      await pumpApp(tester);
      var exited = false;
      tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
        SystemChannels.platform,
        (call) async {
          if (call.method == 'SystemNavigator.pop') exited = true;
          return null;
        },
      );
      addTearDown(
        () => tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
          SystemChannels.platform,
          null,
        ),
      );
      await back(tester);
      expect(exited, isTrue);
    });

    testWidgets('a full-screen page returns to the tab it was opened from', (
      tester,
    ) async {
      final h = await pumpApp(tester);
      await go(tester, h, AppRoutes.chats);
      h.router.push(AppRoutes.member('u1'));
      await tester.pumpAndSettle();
      expect(title('Member'), findsOneWidget);
      await back(tester);
      expect(title('Chats'), findsOneWidget);
      expect(selectedTab(tester), 3);
    });
  });

  group('session redirect', () {
    testWidgets('signed out goes to Welcome', (tester) async {
      final h = await pumpApp(tester);
      h.session(session(MembershipStatus.none, signedIn: false));
      await tester.pumpAndSettle();
      expect(find.text('GYMHIVE'), findsOneWidget);
      await go(tester, h, AppRoutes.profile);
      expect(find.text('GYMHIVE'), findsOneWidget);
    });

    testWidgets('no gym goes to Join a gym', (tester) async {
      final h = await pumpApp(tester);
      h.session(session(MembershipStatus.none));
      await tester.pumpAndSettle();
      expect(title('Join a gym'), findsOneWidget);
      await go(tester, h, AppRoutes.home);
      expect(title('Join a gym'), findsOneWidget);
    });

    testWidgets('pending goes to Waiting for staff approval', (tester) async {
      final h = await pumpApp(tester);
      h.session(session(MembershipStatus.pending));
      await tester.pumpAndSettle();
      expect(title('Waiting for staff approval'), findsOneWidget);
      await go(tester, h, AppRoutes.joinGym);
      expect(title('Waiting for staff approval'), findsOneWidget);
    });

    testWidgets('active goes to Home from every gate', (tester) async {
      final h = await pumpApp(tester);
      h.session(session(MembershipStatus.pending));
      await tester.pumpAndSettle();
      h.session(session(MembershipStatus.active));
      await tester.pumpAndSettle();
      expect(title('Home'), findsOneWidget);
      await go(tester, h, AppRoutes.welcome);
      expect(title('Home'), findsOneWidget);
      await go(tester, h, AppRoutes.joinGymPending);
      expect(title('Home'), findsOneWidget);
    });

    test('sessionRedirect covers every state', () {
      const out = SessionState(
        signedIn: false,
        membershipStatus: MembershipStatus.none,
      );
      expect(sessionRedirect(out, AppRoutes.home), AppRoutes.welcome);
      expect(sessionRedirect(out, AppRoutes.signIn), isNull);
      expect(
        sessionRedirect(session(MembershipStatus.none), AppRoutes.profile),
        AppRoutes.joinGym,
      );
      expect(
        sessionRedirect(session(MembershipStatus.none), AppRoutes.joinGym),
        isNull,
      );
      expect(
        sessionRedirect(session(MembershipStatus.pending), AppRoutes.home),
        AppRoutes.joinGymPending,
      );
      expect(
        sessionRedirect(
          session(MembershipStatus.pending),
          AppRoutes.joinGymPending,
        ),
        isNull,
      );
      expect(
        sessionRedirect(session(MembershipStatus.active), AppRoutes.signIn),
        AppRoutes.home,
      );
      expect(
        sessionRedirect(session(MembershipStatus.active), AppRoutes.profile),
        isNull,
      );
    });
  });
}
