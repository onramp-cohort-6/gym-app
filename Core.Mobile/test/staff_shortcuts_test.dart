import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/profile/profile_providers.dart';
import 'package:gymhive/features/profile/profile_repository.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

Map<String, Object?> _counts({
  int? bookings,
  int? reservations,
  int? checkIns,
}) => {
  'pendingBookings': bookings,
  'openReservations': reservations,
  'todaysCheckIns': checkIns,
};

Future<ProviderContainer> _open(
  WidgetTester tester,
  ResponseBody Function() answer, {
  String route = AppRoutes.staff,
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [
      profileRepositoryProvider.overrideWithValue(
        FakeProfileRepository(latency: Duration.zero),
      ),
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => language,
          adapter: FakeHttpAdapter((_) => answer()),
        ),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.profile);
  await tester.pumpAndSettle();
  if (route != AppRoutes.profile) {
    container.read(routerProvider).push(route);
    await tester.pumpAndSettle();
  }
  return container;
}

ResponseBody _forbidden() => emptyBody(403);

Future<void> _scrollToEnd(WidgetTester tester) async {
  await tester.drag(find.byType(Scrollable).last, const Offset(0, -2000));
  await tester.pumpAndSettle();
}

void main() {
  group('profile entry', () {
    testWidgets('a member never sees it', (tester) async {
      await _open(tester, _forbidden, route: AppRoutes.profile);
      await _scrollToEnd(tester);
      expect(find.text('Membership'), findsOneWidget);
      expect(find.text('Staff shortcuts'), findsNothing);
    });

    testWidgets('staff see it', (tester) async {
      await _open(
        tester,
        () => jsonBody(200, ok(_counts(checkIns: 4))),
        route: AppRoutes.profile,
      );
      await _scrollToEnd(tester);
      expect(find.text('Staff shortcuts'), findsOneWidget);
    });
  });

  group('staff page', () {
    testWidgets('shows only the counts the permissions allow', (tester) async {
      await _open(
        tester,
        () => jsonBody(200, ok(_counts(reservations: 2, checkIns: 41))),
      );
      expect(find.text('Reservations to hand out'), findsOneWidget);
      expect(find.text('2'), findsOneWidget);
      expect(find.text('Check-ins today'), findsOneWidget);
      expect(find.text('41'), findsOneWidget);
      expect(find.text('Bookings waiting for approval'), findsNothing);
    });

    testWidgets('keeps Western digits in Arabic', (tester) async {
      await _open(
        tester,
        () => jsonBody(200, ok(_counts(bookings: 37))),
        language: 'ar',
      );
      expect(find.text('حجوزات بانتظار الموافقة'), findsOneWidget);
      expect(find.text('37'), findsOneWidget);
    });

    testWidgets('a member who opens the address gets no access', (
      tester,
    ) async {
      await _open(tester, _forbidden);
      expect(find.text("You don't have access"), findsOneWidget);
    });

    testWidgets('a failed load can be retried', (tester) async {
      var fail = true;
      await _open(
        tester,
        () => fail ? emptyBody(500) : jsonBody(200, ok(_counts(checkIns: 7))),
      );
      expect(find.text('Try again'), findsOneWidget);
      fail = false;
      await tester.tap(find.text('Try again'));
      await tester.pumpAndSettle();
      expect(find.text('7'), findsOneWidget);
    });

    testWidgets('a server without the route says coming soon', (tester) async {
      await _open(
        tester,
        () => jsonBody(501, {'status': false, 'code': 'Stub.Disabled'}),
      );
      expect(find.text('Coming soon'), findsOneWidget);
    });
  });
}
