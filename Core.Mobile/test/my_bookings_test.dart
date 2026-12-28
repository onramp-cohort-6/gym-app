import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/services/sections/booking_card.dart';
import 'package:gymhive/features/services/services_format.dart';
import 'package:gymhive/features/services/services_providers.dart';
import 'package:gymhive/features/services/services_repository.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_bookings_repository.dart';

final _now = DateTime(2030, 1, 1, 5);

class _Failing extends FakeServicesRepository {
  _Failing() : super(latency: Duration.zero, now: _now);

  @override
  Future<void> withdraw(String bookingId) => throw StateError('offline');
}

Future<void> openBookings(
  WidgetTester tester, {
  ServicesRepository? repository,
  String language = 'en',
  String route = AppRoutes.bookings,
}) async {
  final fake =
      repository ?? FakeServicesRepository(latency: Duration.zero, now: _now);
  final container = ProviderContainer(
    overrides: [
      servicesRepositoryProvider.overrideWithValue(fake),
      bookingsRepositoryProvider.overrideWithValue(
        FakeBookingsRepository(
          fake is FakeServicesRepository
              ? fake
              : FakeServicesRepository(latency: Duration.zero, now: _now),
        ),
      ),
      // Withdraw and cancel are connected by #511; these tests run them on the fake.
      bookingActionsAvailableProvider.overrideWithValue(true),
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
  container.read(routerProvider).push(route);
  await tester.pumpAndSettle();
}

Future<void> tab(WidgetTester tester, String label) async {
  await tester.tap(find.text(label));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('upcoming shows an approved booking with Request cancellation', (
    tester,
  ) async {
    await openBookings(tester);
    expect(find.text('Approved'), findsOneWidget);
    expect(find.text('Request cancellation'), findsOneWidget);
    expect(find.text('Withdraw request'), findsNothing);
  });

  testWidgets('a booking card is read as one label, apart from its action', (
    tester,
  ) async {
    final semantics = tester.ensureSemantics();
    await openBookings(tester);
    final booking = tester
        .widget<BookingCard>(find.byType(BookingCard))
        .booking;
    final time = gymDayAndTimeText(
      tester.element(find.byType(BookingCard)),
      booking.date,
      booking.time,
    );
    final label = tester.getSemantics(find.text('Approved')).label;
    expect(label, contains(booking.serviceName));
    expect(label, contains('Coach ${booking.coachName!}'));
    expect(label, contains(time));
    expect(label, contains('Approved'));
    expect(label, isNot(contains('Request cancellation')));
    semantics.dispose();
  });

  testWidgets('pending shows Requested with Withdraw and no cancel', (
    tester,
  ) async {
    await openBookings(tester);
    await tab(tester, 'Pending');
    expect(find.text('Requested'), findsOneWidget);
    expect(find.text('Cancellation requested'), findsOneWidget);
    expect(find.text('Withdraw request'), findsOneWidget);
    expect(find.text('Request cancellation'), findsNothing);
  });

  testWidgets('history shows the five closed statuses and no actions', (
    tester,
  ) async {
    await openBookings(tester);
    await tab(tester, 'History');
    for (final status in [
      'Attended',
      'Rejected',
      'Cancelled by staff',
      'Withdrawn',
      'No show',
    ]) {
      await tester.scrollUntilVisible(
        find.text(status),
        200,
        scrollable: find
            .descendant(
              of: find.byType(ListView).last,
              matching: find.byType(Scrollable),
            )
            .first,
      );
      expect(find.text(status), findsOneWidget);
    }
    expect(find.text('Withdraw request'), findsNothing);
    expect(find.text('Request cancellation'), findsNothing);
  });

  testWidgets('withdrawing asks first, then moves it to History', (
    tester,
  ) async {
    await openBookings(tester);
    await tab(tester, 'Pending');
    await tester.tap(find.text('Withdraw request'));
    await tester.pumpAndSettle();
    expect(find.text('Withdraw this request?'), findsOneWidget);
    await tester.tap(find.text('Withdraw request').last);
    await tester.pumpAndSettle();
    expect(find.text('Request withdrawn.'), findsOneWidget);
    expect(find.text('Withdraw request'), findsNothing);
  });

  testWidgets('cancelling the dialog changes nothing', (tester) async {
    await openBookings(tester);
    await tester.tap(find.text('Request cancellation'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Cancel'));
    await tester.pumpAndSettle();
    expect(find.text('Request cancellation'), findsOneWidget);
    expect(find.text('Cancellation requested.'), findsNothing);
  });

  testWidgets('requesting cancellation moves the booking to Pending', (
    tester,
  ) async {
    await openBookings(tester);
    await tester.tap(find.text('Request cancellation'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Request cancellation').last);
    await tester.pumpAndSettle();
    expect(find.text('Cancellation requested.'), findsOneWidget);
    expect(find.text('Approved'), findsNothing);
    await tab(tester, 'Pending');
    expect(find.text('Cancellation requested'), findsNWidgets(2));
  });

  testWidgets('a failed withdraw shows the error message', (tester) async {
    await openBookings(tester, repository: _Failing());
    await tab(tester, 'Pending');
    await tester.tap(find.text('Withdraw request'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Withdraw request').last);
    await tester.pumpAndSettle();
    expect(
      find.text('That is no longer possible. The list was refreshed.'),
      findsOneWidget,
    );
  });

  testWidgets('a link to one booking opens My bookings', (tester) async {
    await openBookings(tester, route: AppRoutes.booking('b1'));
    expect(find.text('MY BOOKINGS'), findsOneWidget);
    expect(find.text('Approved'), findsOneWidget);
  });

  testWidgets('the Arabic page is right-to-left and does not overflow', (
    tester,
  ) async {
    await openBookings(tester, language: 'ar');
    expect(find.text('تمت الموافقة'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('تمت الموافقة'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
