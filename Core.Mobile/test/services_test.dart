import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_providers.dart';
import 'package:gymhive/features/services/services_repository.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_bookings_repository.dart';
import 'support/fake_service_catalog_repository.dart';
import 'support/fake_sessions_repository.dart';

class _Empty extends FakeServicesRepository {
  _Empty() : super(latency: Duration.zero);

  @override
  Future<List<Service>> services() async => [];
}

class _Failing extends FakeServicesRepository {
  _Failing() : super(latency: Duration.zero);

  @override
  Future<List<Service>> services() => throw StateError('offline');
}

// A Tuesday at 05:00, so every slot of the day is still ahead.
final _now = DateTime(2030, 1, 1, 5);

Future<void> open(
  WidgetTester tester,
  String route, {
  ServicesRepository? repository,
  String language = 'en',
}) async {
  final fake =
      repository ?? FakeServicesRepository(latency: Duration.zero, now: _now);
  final container = ProviderContainer(
    overrides: [
      servicesRepositoryProvider.overrideWithValue(fake),
      sessionsRepositoryProvider.overrideWithValue(
        FakeSessionsRepository(
          fake is FakeServicesRepository
              ? fake
              : FakeServicesRepository(latency: Duration.zero, now: _now),
        ),
      ),
      serviceCatalogRepositoryProvider.overrideWithValue(
        FakeServiceCatalogRepository(
          fake is FakeServicesRepository
              ? fake
              : FakeServicesRepository(latency: Duration.zero, now: _now),
        ),
      ),
      bookingsRepositoryProvider.overrideWithValue(
        FakeBookingsRepository(
          fake is FakeServicesRepository
              ? fake
              : FakeServicesRepository(latency: Duration.zero, now: _now),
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
  container.read(routerProvider).go(AppRoutes.explore);
  await tester.pumpAndSettle();
  container.read(routerProvider).push(route);
  await tester.pumpAndSettle();
}

/// The scrollable of the page on top: the last list on screen, not the
/// scrollable inside a text field.
Finder _pageScrollable() => find
    .descendant(
      of: find.byType(ListView).last,
      matching: find.byType(Scrollable),
    )
    .first;

Future<void> tapText(WidgetTester tester, String text) async {
  await tester.scrollUntilVisible(
    find.text(text),
    200,
    scrollable: _pageScrollable(),
  );
  // scrollUntilVisible stops once the item is built, which can be just
  // outside the screen: bring it fully into view before tapping.
  await tester.ensureVisible(find.text(text));
  await tester.pumpAndSettle();
  await tester.tap(find.text(text));
  await tester.pumpAndSettle();
}

void main() {
  group('services list', () {
    testWidgets('lists the services with price and coach', (tester) async {
      await open(tester, AppRoutes.services);
      expect(find.text('HIIT Turf Conditioning'), findsOneWidget);
      expect(find.text('Strength Coaching Session'), findsOneWidget);
      expect(find.text('Included'), findsOneWidget);
      expect(find.textContaining('\$18'), findsOneWidget);
    });

    testWidgets('the 1-on-1 filter keeps only personal training', (
      tester,
    ) async {
      await open(tester, AppRoutes.services);
      await tester.tap(find.text('1-on-1 training').first);
      await tester.pumpAndSettle();
      expect(find.text('Strength Coaching Session'), findsOneWidget);
      expect(find.text('HIIT Turf Conditioning'), findsNothing);
    });

    testWidgets('an empty list shows the empty view', (tester) async {
      await open(tester, AppRoutes.services, repository: _Empty());
      expect(find.text('No services here yet'), findsOneWidget);
    });

    testWidgets('a failed load shows the error view', (tester) async {
      await open(tester, AppRoutes.services, repository: _Failing());
      expect(find.byType(FilledButton), findsOneWidget);
    });
  });

  group('service detail', () {
    testWidgets('a service that needs approval says so and shows the price', (
      tester,
    ) async {
      await open(tester, AppRoutes.service('s1'));
      expect(find.text('HIIT Turf Conditioning'), findsOneWidget);
      expect(find.textContaining('Staff approval required'), findsOneWidget);
      expect(find.textContaining('Pay at club'), findsOneWidget);
      expect(find.text('Upcoming sessions'), findsOneWidget);
    });

    testWidgets('an included service has no approval notice', (tester) async {
      await open(tester, AppRoutes.service('s3'));
      expect(find.textContaining('Staff approval required'), findsNothing);
      expect(find.text('Included'), findsOneWidget);
    });
  });

  group('book a session', () {
    testWidgets('a full slot cannot be chosen', (tester) async {
      await open(tester, AppRoutes.bookService('s1'));
      expect(find.text('Full'), findsOneWidget);
      await tester.tap(find.textContaining('7:00'));
      await tester.pumpAndSettle();
      expect(find.textContaining('Selected:'), findsNothing);
    });

    testWidgets('a service that needs approval ends as Requested', (
      tester,
    ) async {
      await open(tester, AppRoutes.bookService('s1'));
      await tester.ensureVisible(find.textContaining('12:30'));
      await tester.tap(find.textContaining('12:30'));
      await tester.pumpAndSettle();
      expect(find.textContaining('Selected:'), findsOneWidget);
      await tapText(tester, 'Send booking request');
      expect(find.text('Booking request sent'), findsOneWidget);
      expect(find.text('Booking approved'), findsNothing);
    });

    testWidgets('a service without approval ends as Approved at once', (
      tester,
    ) async {
      await open(tester, AppRoutes.bookService('s3'));
      await tester.ensureVisible(find.textContaining('12:30'));
      await tester.tap(find.textContaining('12:30'));
      await tester.pumpAndSettle();
      await tapText(tester, 'Book now');
      expect(find.text('Booking approved'), findsOneWidget);
    });

    testWidgets('a failed request shows the banner and keeps the form', (
      tester,
    ) async {
      await open(tester, AppRoutes.bookService('s3'));
      await tester.ensureVisible(find.textContaining('12:30'));
      await tester.tap(find.textContaining('12:30'));
      await tester.pumpAndSettle();
      await tester.scrollUntilVisible(
        find.byType(TextFormField),
        200,
        scrollable: _pageScrollable(),
      );
      await tester.enterText(find.byType(TextFormField), 'fail');
      await tapText(tester, 'Book now');
      expect(
        find.textContaining('Could not send your request'),
        findsOneWidget,
      );
      expect(find.text('Booking approved'), findsNothing);
    });

    testWidgets('choosing a coach filters the slots', (tester) async {
      await open(tester, AppRoutes.bookService('s1'));
      await tester.tap(find.text('Marcus Vance'));
      await tester.pumpAndSettle();
      expect(find.textContaining('Main Turf Zone · Nadia'), findsNothing);
      expect(find.textContaining('Main Turf Zone · Marcus'), findsWidgets);
    });
  });

  testWidgets('the Arabic booking page is right-to-left, no overflow', (
    tester,
  ) async {
    await open(tester, AppRoutes.bookService('s1'), language: 'ar');
    expect(find.text('المدرب'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('المدرب'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('the service detail fits 320x640 at 150% text in $language', (
      tester,
    ) async {
      tester.view.devicePixelRatio = 1;
      tester.view.physicalSize = const Size(320, 640);
      tester.platformDispatcher.textScaleFactorTestValue = 1.5;
      addTearDown(tester.view.reset);
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await open(tester, AppRoutes.service('s1'), language: language);
      expect(tester.takeException(), isNull);
    });
  }

  testWidgets('the Arabic services list does not overflow', (tester) async {
    await open(tester, AppRoutes.services, language: 'ar');
    expect(tester.takeException(), isNull);
  });
}
