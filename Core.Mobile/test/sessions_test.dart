import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_providers.dart';
import 'package:gymhive/features/services/services_repository.dart';
import 'package:gymhive/features/services/sessions_repository.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart'
    show GymDate, GymTime, bookingsApiProvider;
import 'package:material_ui/material_ui.dart';

import 'support/fake_api.dart';
import 'support/fake_service_catalog_repository.dart';

Map<String, Object?> _row(
  String id, {
  String startsAt = '22122026 15:00:00',
  String date = '22122026',
  String time = '18:00',
  String status = 'Scheduled',
  int spotsLeft = 3,
  String? myBookingStatus,
  Object? coach = const {
    'userId': 'c-1',
    'displayName': 'Maya',
    'avatarUrl': null,
  },
}) => {
  'id': id,
  'startsAt': startsAt,
  'endsAt': '22122026 15:45:00',
  'localDate': date,
  'localStartTime': time,
  'coach': coach,
  'spaceName': 'Studio A',
  'capacity': 12,
  'spotsLeft': spotsLeft,
  'status': status,
  'myBookingId': myBookingStatus == null ? null : 'b-$id',
  'myBookingStatus': myBookingStatus,
};

// 22 Dec 2026, 10:00 on the phone.
final _now = DateTime(2026, 12, 22, 10);

(RealSessionsRepository, List<Object>) _real(List<Map<String, Object?>> rows) {
  final (container, adapter) = fakeApiContainer((_) => {'items': rows});
  return (
    RealSessionsRepository(
      container.read(bookingsApiProvider),
      now: () => _now,
    ),
    adapter.requests,
  );
}

class _Stub implements SessionsRepository {
  _Stub(this.answer);

  final Future<List<ServiceSession>> Function() answer;

  @override
  Future<List<ServiceSession>> sessions(String serviceId) => answer();
}

ServiceSession _session(String id, {int spotsLeft = 3, BookingStatus? mine}) =>
    ServiceSession(
      id: id,
      date: const GymDate(2030, 1, 2),
      time: const GymTime(18, 0),
      startsAt: DateTime.utc(2030, 1, 2, 15),
      capacity: 12,
      spotsLeft: spotsLeft,
      coach: const Coach(id: 'c-1', name: 'Maya'),
      spaceName: 'Studio A',
      myBookingStatus: mine,
    );

Future<void> _open(
  WidgetTester tester,
  SessionsRepository sessions, {
  String language = 'en',
}) async {
  final services = FakeServicesRepository(latency: Duration.zero);
  final container = ProviderContainer(
    overrides: [
      serviceCatalogRepositoryProvider.overrideWithValue(
        FakeServiceCatalogRepository(services),
      ),
      sessionsRepositoryProvider.overrideWithValue(sessions),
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
  container.read(routerProvider).push(AppRoutes.service('s1'));
  await tester.pumpAndSettle();
}

void main() {
  group('the real sessions repository', () {
    test('asks for gym-local days around the phone day', () async {
      final (repository, requests) = _real([]);
      await repository.sessions('s-1');
      final request = requests.single as dynamic;
      expect(request.path, '/api/v1/services/s-1/sessions');
      // A day early, because the gym's day can be a day behind the phone's; 14 days ahead.
      expect(request.queryParameters, {'from': '21122026', 'to': '05012027'});
    });

    test(
      'lists the sessions soonest first, whatever order they come in',
      () async {
        final (repository, _) = _real([
          _row('later', startsAt: '23122026 15:00:00', date: '23122026'),
          _row('sooner'),
        ]);
        final sessions = await repository.sessions('s-1');
        expect([for (final s in sessions) s.id], ['sooner', 'later']);
      },
    );

    test('keeps the gym-local day and time as they are', () async {
      final (repository, _) = _real([_row('x-1', myBookingStatus: 'Approved')]);
      final session = (await repository.sessions('s-1')).single;
      expect(session.date, const GymDate(2026, 12, 22));
      expect(session.time, const GymTime(18, 0));
      expect(session.startsAt, DateTime.utc(2026, 12, 22, 15));
      expect(session.spotsLeft, 3);
      expect(session.coach?.name, 'Maya');
      expect(session.spaceName, 'Studio A');
      expect(session.myBookingStatus, BookingStatus.approved);
      expect(session.isBooked, isTrue);
    });

    test(
      'drops cancelled sessions and sessions that already started',
      () async {
        final (repository, _) = _real([
          _row('past', startsAt: '22122026 07:00:00', time: '10:00'),
          _row('cancelled', status: 'Cancelled'),
          _row('done', status: 'Done'),
          _row('open'),
        ]);
        final sessions = await repository.sessions('s-1');
        expect([for (final s in sessions) s.id], ['open']);
      },
    );

    test('a session with no coach and a full one are still listed', () async {
      final (repository, _) = _real([_row('x-1', coach: null, spotsLeft: 0)]);
      final session = (await repository.sessions('s-1')).single;
      expect(session.coach, isNull);
      expect(session.isFull, isTrue);
      expect(session.isBookable, isFalse);
    });
  });

  group('the service detail with real sessions', () {
    testWidgets('shows places left, a booked and a full session', (
      tester,
    ) async {
      await _open(
        tester,
        _Stub(
          () async => [
            _session('a'),
            _session('b', mine: BookingStatus.requested),
            _session('c', spotsLeft: 0),
          ],
        ),
      );
      expect(find.text('3 spots left'), findsOneWidget);
      expect(find.text('Booked'), findsOneWidget);
      expect(find.text('Full'), findsOneWidget);
      // 18:00 on the gym's clock, whatever the phone's zone is.
      expect(find.textContaining('6:00'), findsNWidgets(3));
    });

    testWidgets('no sessions says so', (tester) async {
      await _open(tester, _Stub(() async => []));
      expect(find.text('No upcoming sessions.'), findsOneWidget);
    });

    testWidgets('a failed load shows the retry view and retries', (
      tester,
    ) async {
      var calls = 0;
      await _open(
        tester,
        _Stub(() async {
          if (calls++ == 0) throw StateError('offline');
          return [_session('a')];
        }),
      );
      expect(find.text('3 spots left'), findsNothing);
      await tester.tap(find.byType(FilledButton).first);
      await tester.pumpAndSettle();
      expect(find.text('3 spots left'), findsOneWidget);
    });

    testWidgets('Arabic reads right to left with Western digits', (
      tester,
    ) async {
      await _open(tester, _Stub(() async => [_session('a')]), language: 'ar');
      expect(find.textContaining('3'), findsWidgets);
      expect(find.textContaining('٣'), findsNothing);
      expect(
        Directionality.of(tester.element(find.byType(Scaffold).last)),
        TextDirection.rtl,
      );
    });
  });
}
