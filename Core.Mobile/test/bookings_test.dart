import 'dart:async';

import 'package:dio/dio.dart' show RequestOptions, ResponseBody;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/services/bookings_repository.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_providers.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart'
    show GymDate, GymTime, bookingsApiProvider;
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

const _session = {
  'sessionId': 'x-1',
  'serviceName': 'Spin',
  'startsAt': '22122026 15:00:00',
  'localDate': '22122026',
  'localStartTime': '18:00',
  'coachName': 'Maya',
  'spaceName': 'Studio A',
};

Map<String, Object?> _mine(String id) => {
  'id': id,
  'status': 'Requested',
  'serviceName': 'Spin $id',
  'kind': 'Class',
  'coachName': 'Maya',
  'spaceName': 'Studio A',
  'startsAt': '22122026 15:00:00',
  'localDate': '22122026',
  'localStartTime': '18:00',
  'note': null,
  'canWithdraw': true,
  'canCancel': false,
};

(RealBookingsRepository, FakeHttpAdapter) _real(
  ResponseBody Function(RequestOptions request) respond,
) {
  final adapter = FakeHttpAdapter(respond);
  final container = ProviderContainer(
    overrides: [
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => 'en',
          adapter: adapter,
        ),
      ),
    ],
  );
  addTearDown(container.dispose);
  return (RealBookingsRepository(container.read(bookingsApiProvider)), adapter);
}

ResponseBody _refused(int status, String code) => jsonBody(status, {
  'status': false,
  'message': 'x',
  'code': code,
  'errors': null,
  'payload': null,
});

class _Recording implements BookingsRepository {
  _Recording({this.failures = 0});

  int failures;
  final keys = <String>[];

  @override
  Future<BookingCreated> book(
    String sessionId, {
    String? note,
    required String idempotencyKey,
  }) async {
    keys.add(idempotencyKey);
    if (failures > 0) {
      failures--;
      throw const BookingException(BookingFailure.network);
    }
    return BookingCreated(
      id: 'b-1',
      status: BookingStatus.requested,
      serviceName: 'Spin',
      date: const GymDate(2030, 1, 2),
      time: const GymTime(18, 0),
    );
  }

  @override
  Future<BookingPage> myBookings(MyBookingView view, {String? cursor}) async =>
      const BookingPage(items: []);

  @override
  Future<void> withdraw(String bookingId) => throw UnimplementedError();

  @override
  Future<CancelOutcome> requestCancel(String bookingId) =>
      throw UnimplementedError();
}

class _Pages implements BookingsRepository {
  _Pages({this.failNextPage = false, this.holdNextPage});

  final bool failNextPage;

  /// The next page is answered only once this completes.
  final Completer<void>? holdNextPage;
  final cursors = <String?>[];

  @override
  Future<BookingCreated> book(
    String sessionId, {
    String? note,
    required String idempotencyKey,
  }) => throw UnimplementedError();

  MyBooking _row(String name) => MyBooking(
    id: name,
    status: BookingStatus.approved,
    serviceName: name,
    kind: ServiceKind.groupClass,
    date: const GymDate(2030, 1, 2),
    time: const GymTime(18, 0),
    startsAt: DateTime.utc(2030, 1, 2, 15),
    canWithdraw: false,
    canCancel: true,
  );

  @override
  Future<BookingPage> myBookings(MyBookingView view, {String? cursor}) async {
    cursors.add(cursor);
    if (cursor != null) await holdNextPage?.future;
    if (cursor != null && failNextPage) {
      throw const BookingException(BookingFailure.network);
    }
    return cursor == null
        ? BookingPage(items: [_row('Spin first')], nextCursor: 'next-1')
        : BookingPage(items: [_row('Yoga second')]);
  }

  @override
  Future<void> withdraw(String bookingId) => throw UnimplementedError();

  /// What the next cancel answers, and how it fails (null = it works).
  CancelOutcome outcome = CancelOutcome.cancelRequested;
  BookingActionFailure? fail;
  final cancelled = <String>[];

  @override
  Future<CancelOutcome> requestCancel(String bookingId) async {
    if (fail != null) throw BookingActionException(fail!);
    cancelled.add(bookingId);
    return outcome;
  }
}

Future<void> _openBookings(
  WidgetTester tester,
  BookingsRepository repository, {
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [bookingsRepositoryProvider.overrideWithValue(repository)],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.profile);
  await tester.pumpAndSettle();
  container.read(routerProvider).push(AppRoutes.bookings);
  await tester.pumpAndSettle();
}

void main() {
  group('the real bookings repository', () {
    test('books with the key and keeps the gym-local day and time', () async {
      final (repository, adapter) = _real(
        (_) => jsonBody(
          200,
          ok({'id': 'b-1', 'status': 'Approved', 'session': _session}),
        ),
      );
      final created = await repository.book(
        'x-1',
        note: 'hi',
        idempotencyKey: 'key-1',
      );
      expect(adapter.requests.single.headers['Idempotency-Key'], 'key-1');
      expect(created.status, BookingStatus.approved);
      expect(created.serviceName, 'Spin');
      expect(created.date, const GymDate(2026, 12, 22));
      expect(created.time, const GymTime(18, 0));
    });

    test('maps the booking refusals', () async {
      for (final (status, code, expected) in [
        (409, 'Booking.SessionFull', BookingFailure.sessionFull),
        (409, 'Booking.AlreadyBooked', BookingFailure.alreadyBooked),
        (409, 'Session.NotBookable', BookingFailure.notBookable),
        (404, 'Session.NotFound', BookingFailure.notBookable),
        (403, 'Booking.NotAllowed', BookingFailure.notAllowed),
        (409, 'Idempotency.InProgress', BookingFailure.inProgress),
        (409, 'Idempotency.KeyReused', BookingFailure.other),
      ]) {
        final (repository, _) = _real((_) => _refused(status, code));
        await expectLater(
          repository.book('x-1', idempotencyKey: 'k'),
          throwsA(
            isA<BookingException>().having(
              (e) => e.failure,
              'failure',
              expected,
            ),
          ),
          reason: code,
        );
      }
    });

    test('reads a page of my bookings and sends the cursor on', () async {
      final (repository, adapter) = _real(
        (_) => jsonBody(
          200,
          ok({
            'items': [_mine('a'), _mine('b')],
            'nextCursor': 'c-2',
          }),
        ),
      );
      final page = await repository.myBookings(
        MyBookingView.pending,
        cursor: 'c-1',
      );
      expect(adapter.requests.single.path, '/api/v1/me/bookings');
      expect(adapter.requests.single.queryParameters, {
        'view': 'Pending',
        'cursor': 'c-1',
      });
      expect(page.nextCursor, 'c-2');
      expect(page.items.map((b) => b.id), ['a', 'b']);
      expect(page.items.first.date, const GymDate(2026, 12, 22));
      expect(page.items.first.time, const GymTime(18, 0));
      expect(page.items.first.canWithdraw, isTrue);
    });
  });

  group('the real withdraw and cancel', () {
    test('withdraw posts to the booking', () async {
      final (repository, adapter) = _real(
        (_) => jsonBody(200, ok({'id': 'b-1', 'status': 'Withdrawn'})),
      );
      await repository.withdraw('b-1');
      expect(adapter.requests.single.path, '/api/v1/bookings/b-1/withdraw');
    });

    test('a cancel tells Cancelled from CancelRequested', () async {
      for (final (status, expected) in [
        ('Cancelled', CancelOutcome.cancelled),
        ('CancelRequested', CancelOutcome.cancelRequested),
      ]) {
        final (repository, adapter) = _real(
          (_) => jsonBody(200, ok({'id': 'b-1', 'status': status})),
        );
        expect(await repository.requestCancel('b-1'), expected);
        expect(adapter.requests.single.path, '/api/v1/bookings/b-1/cancel');
      }
    });

    test('refusals are not allowed', () async {
      for (final code in [
        'Booking.NotFound',
        'Booking.WithdrawNotAllowed',
        'Booking.CancelNotAllowed',
      ]) {
        final (repository, _) = _real((_) => _refused(409, code));
        await expectLater(
          repository.withdraw('b-1'),
          throwsA(
            isA<BookingActionException>().having(
              (e) => e.failure,
              'failure',
              BookingActionFailure.notAllowed,
            ),
          ),
          reason: code,
        );
        await expectLater(
          repository.requestCancel('b-1'),
          throwsA(isA<BookingActionException>()),
          reason: code,
        );
      }
    });
  });

  group('the Idempotency-Key', () {
    ProviderContainer container(_Recording repository) {
      final c = ProviderContainer(
        overrides: [bookingsRepositoryProvider.overrideWithValue(repository)],
      );
      addTearDown(c.dispose);
      c.listen(bookSessionProvider, (_, _) {});
      return c;
    }

    test('a retry of the same request reuses its key', () async {
      final repository = _Recording(failures: 2);
      final c = container(repository);
      final notifier = c.read(bookSessionProvider.notifier);
      await notifier.submit('x-1', note: 'hi');
      await notifier.submit('x-1', note: 'hi');
      await notifier.submit('x-1', note: 'hi');
      expect(repository.keys, hasLength(3));
      expect(repository.keys.toSet(), hasLength(1));
      expect(c.read(bookSessionProvider).status, BookStatus.done);
    });

    test('another session or note, or a new booking, gets a new key', () async {
      final repository = _Recording(failures: 1);
      final c = container(repository);
      final notifier = c.read(bookSessionProvider.notifier);
      await notifier.submit('x-1');
      await notifier.submit('x-2');
      await notifier.submit('x-2', note: 'later');
      notifier.reset();
      await notifier.submit('x-2', note: 'later');
      expect(repository.keys.toSet(), hasLength(4));
    });
  });

  group('My bookings', () {
    testWidgets('pull to refresh reads the first page again', (tester) async {
      final repository = _Pages();
      await _openBookings(tester, repository);
      await tester.fling(find.text('Spin first'), const Offset(0, 400), 1000);
      await tester.pumpAndSettle();
      expect(repository.cursors, [null, null]);
    });

    testWidgets('says so when the next page cannot be read', (tester) async {
      await _openBookings(tester, _Pages(failNextPage: true));
      await tester.scrollUntilVisible(
        find.text('Show more'),
        200,
        scrollable: find
            .descendant(
              of: find.byType(ListView).last,
              matching: find.byType(Scrollable),
            )
            .first,
      );
      await tester.tap(find.text('Show more'));
      await tester.pumpAndSettle();
      expect(
        find.text('Could not load more bookings. Try again.'),
        findsOneWidget,
      );
      expect(find.text('Spin first'), findsOneWidget);
    });

    testWidgets('Show more shows that the next page is loading', (
      tester,
    ) async {
      final answer = Completer<void>();
      final repository = _Pages(holdNextPage: answer);
      await _openBookings(tester, repository);
      await tester.scrollUntilVisible(
        find.text('Show more'),
        200,
        scrollable: find
            .descendant(
              of: find.byType(ListView).last,
              matching: find.byType(Scrollable),
            )
            .first,
      );
      expect(find.byType(AppSpinner), findsNothing);
      await tester.tap(find.text('Show more'));
      await tester.pump();
      expect(find.byType(AppSpinner), findsOneWidget);
      await tester.tap(find.text('Show more'));
      expect(repository.cursors, [null, 'next-1']);
      answer.complete();
      await tester.pumpAndSettle();
      expect(find.byType(AppSpinner), findsNothing);
      expect(find.text('Yoga second'), findsOneWidget);
    });

    testWidgets('shows more when there is a next page', (tester) async {
      final repository = _Pages();
      await _openBookings(tester, repository);
      expect(find.text('Spin first'), findsOneWidget);
      expect(find.text('Yoga second'), findsNothing);
      await tester.scrollUntilVisible(
        find.text('Show more'),
        200,
        scrollable: find
            .descendant(
              of: find.byType(ListView).last,
              matching: find.byType(Scrollable),
            )
            .first,
      );
      await tester.tap(find.text('Show more'));
      await tester.pumpAndSettle();
      expect(find.text('Spin first'), findsOneWidget);
      expect(find.text('Yoga second'), findsOneWidget);
      expect(repository.cursors, [null, 'next-1']);
      expect(find.text('Show more'), findsNothing);
    });

    Future<void> cancelFirst(WidgetTester tester) async {
      await tester.tap(find.text('Request cancellation'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Request cancellation').last);
      await tester.pumpAndSettle();
    }

    testWidgets('withdraw and cancel are offered on the real list', (
      tester,
    ) async {
      await _openBookings(tester, _Pages());
      expect(find.text('Request cancellation'), findsOneWidget);
    });

    testWidgets('a cancel outside the window says the booking is cancelled', (
      tester,
    ) async {
      final repository = _Pages()..outcome = CancelOutcome.cancelled;
      await _openBookings(tester, repository);
      await cancelFirst(tester);
      expect(find.text('Booking cancelled.'), findsOneWidget);
      expect(find.text('Cancellation requested.'), findsNothing);
      expect(repository.cancelled, ['Spin first']);
    });

    testWidgets('a cancel inside the window says staff still decide', (
      tester,
    ) async {
      await _openBookings(tester, _Pages());
      await cancelFirst(tester);
      expect(find.text('Cancellation requested.'), findsOneWidget);
      expect(find.text('Booking cancelled.'), findsNothing);
    });

    testWidgets('a refused cancel shows the refresh message', (tester) async {
      final repository = _Pages()..fail = BookingActionFailure.notAllowed;
      await _openBookings(tester, repository);
      await cancelFirst(tester);
      expect(
        find.text('That is no longer possible. The list was refreshed.'),
        findsOneWidget,
      );
    });

    testWidgets('a lost connection shows the connection message', (
      tester,
    ) async {
      final repository = _Pages()..fail = BookingActionFailure.network;
      await _openBookings(tester, repository);
      await cancelFirst(tester);
      expect(
        find.text('That is no longer possible. The list was refreshed.'),
        findsNothing,
      );
      expect(find.byType(SnackBar), findsOneWidget);
    });
  });
}
