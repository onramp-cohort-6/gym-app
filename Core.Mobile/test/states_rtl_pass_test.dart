import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/app/staff_shortcuts_provider.dart';
import 'package:gymhive/features/assistant/assistant_providers.dart';
import 'package:gymhive/features/assistant/assistant_repository.dart';
import 'package:gymhive/features/staff_shortcuts/staff_shortcuts_providers.dart';
import 'package:gymhive/infrastructure/api/staff_api.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

const _signedOut = SessionState(
  signedIn: false,
  membershipStatus: MembershipStatus.none,
);
const _noGym = SessionState(
  signedIn: true,
  membershipStatus: MembershipStatus.none,
);
const _pending = SessionState(
  signedIn: true,
  membershipStatus: MembershipStatus.pending,
);
const _active = SessionState(
  signedIn: true,
  membershipStatus: MembershipStatus.active,
);

const _partners = {
  'items': [
    {
      'userId': 'u1',
      'displayName': 'Abdelrahman Al-Mansoor Haddad',
      'avatarUrl': null,
      'goals': 'Get back into running, 5K first, then strength.',
      'experienceLevel': 'Intermediate',
      'preferredTimes': [
        {'day': 'Monday', 'from': '18:00', 'to': '19:30'},
        {'day': 'Saturday', 'from': '09:00', 'to': '10:30'},
      ],
      'requestState': 'Waiting',
      'canRequestFrom': '26122026 10:00:00',
    },
  ],
  'nextCursor': 'more',
};

/// Every screen of this app that is built (not a placeholder), with the
/// session it needs.
final _screens = <(String, SessionState)>[
  (AppRoutes.welcome, _signedOut),
  (AppRoutes.signIn, _signedOut),
  (AppRoutes.signUp, _signedOut),
  (AppRoutes.forgotPassword, _signedOut),
  (AppRoutes.directory, _signedOut),
  (AppRoutes.directoryGym('d1'), _signedOut),
  (AppRoutes.joinGym, _noGym),
  (AppRoutes.joinGymPending, _pending),
  (AppRoutes.gymSwitcher, _active),
  (AppRoutes.profile, _active),
  (AppRoutes.editProfile, _active),
  (AppRoutes.explore, _active),
  (AppRoutes.services, _active),
  (AppRoutes.service('s1'), _active),
  (AppRoutes.bookings, _active),
  (AppRoutes.invite, _active),
  (AppRoutes.settings, _active),
  (AppRoutes.security, _active),
  (AppRoutes.privacy, _active),
  (AppRoutes.staff, _active),
  (AppRoutes.leaveGym, _active),
  (AppRoutes.chats, _active),
  (AppRoutes.generalChannel, _active),
  (AppRoutes.directChat('c1'), _active),
  (AppRoutes.partners, _active),
  (AppRoutes.buddies, _active),
  (AppRoutes.member('u1'), _active),
  (AppRoutes.partnerRequests, _active),
  (AppRoutes.partnership('pt1'), _active),
  (AppRoutes.assistant, _active),
  (AppRoutes.coach, _active),
  (AppRoutes.coachPlan('cp1'), _active),
  (AppRoutes.coachBookingsFor('cp1'), _active),
  (AppRoutes.reel('p1'), _active),
  (AppRoutes.story('s1'), _active),
  (AppRoutes.storyViewers('s1'), _active),
  (AppRoutes.reportContent(type: 'post', targetId: 'p1'), _active),
  (AppRoutes.notifications, _active),
  (AppRoutes.leaderboard, _active),
  (AppRoutes.shop, _active),
  (AppRoutes.shopItem('s1'), _active),
  (AppRoutes.reserveShopItem('s1'), _active),
  (AppRoutes.reservations, _active),
  (AppRoutes.points, _active),
  (AppRoutes.pointsHistory, _active),
  (AppRoutes.badges, _active),
  (AppRoutes.checkIn, _active),
];

void main() {
  for (final language in ['en', 'ar']) {
    for (final (route, session) in _screens) {
      testWidgets('$route fits a small phone with large text in $language', (
        tester,
      ) async {
        tester.view.devicePixelRatio = 1;
        tester.view.physicalSize = const Size(320, 640);
        tester.platformDispatcher.textScaleFactorTestValue = 1.5;
        addTearDown(tester.view.reset);
        addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);

        final container = ProviderContainer(
          overrides: [
            // The partner screens read the API: one member with long text.
            dioProvider.overrideWithValue(
              createApiDio(
                baseUrl: 'http://api.test',
                tokens: InMemoryTokenProvider(),
                language: () => language,
                adapter: FakeHttpAdapter((_) => jsonBody(200, ok(_partners))),
              ),
            ),
            assistantRepositoryProvider.overrideWithValue(
              FakeAssistantRepository(latency: Duration.zero),
            ),
            joinRequestCountProvider.overrideWith((ref, gymId) => 5),
            staffShortcutsProvider.overrideWith(
              (ref, gymId) => const StaffShortcutsDto(
                pendingBookings: 1234,
                openReservations: 2,
                todaysCheckIns: 41,
                pendingJoinRequests: 5,
              ),
            ),
          ],
        );
        addTearDown(container.dispose);
        container.read(localeProvider.notifier).select(Locale(language));
        container.read(sessionProvider.notifier).set(session);
        await tester.pumpWidget(
          UncontrolledProviderScope(
            container: container,
            child: const GymhiveApp(),
          ),
        );
        container.read(routerProvider).go(route);
        // The first frame is the loading state.
        await tester.pump();
        expect(tester.takeException(), isNull, reason: 'loading');
        await tester.pumpAndSettle(const Duration(seconds: 2));
        expect(tester.takeException(), isNull, reason: 'loaded');
        expect(find.byType(Scaffold), findsWidgets);
        final scaffold = find.byType(Scaffold).last;
        expect(
          Directionality.of(tester.element(scaffold)),
          language == 'ar' ? TextDirection.rtl : TextDirection.ltr,
        );
      });
    }
  }
}
