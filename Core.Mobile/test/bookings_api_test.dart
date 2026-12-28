import 'dart:convert';

import 'package:dio/dio.dart' show RequestOptions;

import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart';

import 'support/fake_api.dart';

const _coach = {'userId': 'c-1', 'displayName': 'Maya', 'avatarUrl': null};

Map<String, Object?> _myBooking({String status = 'Requested'}) => {
  'id': 'b-1',
  'status': status,
  'serviceName': 'Spin',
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

(BookingsApi, List<RequestOptions>) _api(
  Object? Function(String path) payload,
) {
  final (container, adapter) = fakeApiContainer(payload);
  return (container.read(bookingsApiProvider), adapter.requests);
}

void main() {
  test(
    'services come back as a cursor page, filtered by kind and gym-local day',
    () async {
      final (api, requests) = _api(
        (_) => {
          'items': [
            {
              'id': 's-1',
              'name': 'Spin',
              'kind': 'Class',
              'description': null,
              'durationMinutes': 45,
              'price': null,
              'requiresApproval': true,
              'coaches': [
                {..._coach, 'title': 'Head coach'},
              ],
              'nextSession': {
                'id': 'x-1',
                'startsAt': '22122026 15:00:00',
                'localDate': '22122026',
                'localStartTime': '17:00',
                'spotsLeft': 3,
              },
              'isActive': true,
            },
          ],
          'nextCursor': null,
        },
      );

      final page = await api.services(
        kind: ServiceKind.class2,
        date: const GymDate(2026, 12, 22),
      );

      expect(requests.single.path, '/api/v1/services');
      expect(requests.single.queryParameters, {
        'kind': 'Class',
        'date': '22122026',
      });
      expect(page.items.single.price, isNull);
      expect(
        page.items.single.nextSession!.startsAtUtc,
        DateTime.utc(2026, 12, 22, 15),
      );
      expect(page.hasMore, isFalse);
    },
  );

  test(
    'sessions send the gym-local range and expose gym-local values',
    () async {
      final (api, requests) = _api(
        (_) => {
          'items': [
            {
              'id': 'x-1',
              'startsAt': '22122026 15:00:00',
              'endsAt': '22122026 15:45:00',
              'localDate': '22122026',
              'localStartTime': '18:00',
              'coach': _coach,
              'spaceName': 'Studio A',
              'capacity': 12,
              'spotsLeft': 3,
              'status': 'Scheduled',
              'myBookingId': null,
              'myBookingStatus': null,
            },
          ],
        },
      );

      final sessions = await api.sessions(
        's-1',
        from: const GymDate(2026, 12, 21),
        to: const GymDate(2026, 12, 27),
      );

      expect(requests.single.path, '/api/v1/services/s-1/sessions');
      expect(requests.single.queryParameters, {
        'from': '21122026',
        'to': '27122026',
      });
      final session = sessions.single;
      expect(session.gymDate, const GymDate(2026, 12, 22));
      expect(session.gymStartTime, const GymTime(18, 0));
      expect(session.endsAtUtc, DateTime.utc(2026, 12, 22, 15, 45));
      expect(session.myBookingStatus, isNull);
      expect(session.status, SessionStatus.scheduled);
    },
  );

  test('a booking sends its body and an Idempotency-Key', () async {
    final (api, requests) = _api(
      (_) => {
        'id': 'b-1',
        'status': 'Requested',
        'session': {
          'sessionId': 'x-1',
          'serviceName': 'Spin',
          'startsAt': '22122026 15:00:00',
          'localDate': '22122026',
          'localStartTime': '18:00',
          'coachName': 'Maya',
          'spaceName': 'Studio A',
        },
      },
    );

    final created = await api.book(
      sessionId: 'x-1',
      note: 'First time',
      idempotencyKey: 'key-1',
    );
    await api.book(sessionId: 'x-1', idempotencyKey: 'key-1');

    final [first, second] = requests;
    expect(first.method, 'POST');
    expect(first.path, '/api/v1/bookings');
    expect(first.headers['Idempotency-Key'], 'key-1');
    expect(jsonDecode(first.data as String), {
      'sessionId': 'x-1',
      'note': 'First time',
    });
    expect(second.headers['Idempotency-Key'], 'key-1');
    expect(created.status, BookingStatus.requested);
    expect(created.session.gymStartTime, const GymTime(18, 0));
  });

  test('my bookings, withdraw and cancel', () async {
    final (api, requests) = _api(
      (path) => path == '/api/v1/me/bookings'
          ? {
              'items': [_myBooking()],
              'nextCursor': 'next',
            }
          : {
              'id': 'b-1',
              'status': path.endsWith('withdraw')
                  ? 'Withdrawn'
                  : 'CancelRequested',
            },
    );

    final page = await api.myBookings(view: MyBookingView.pending);
    final withdrawn = await api.withdraw('b-1');
    final cancelled = await api.requestCancel('b-1');

    expect(requests.first.queryParameters, {'view': 'Pending'});
    expect(page.items.single.gymDate, const GymDate(2026, 12, 22));
    expect(page.hasMore, isTrue);
    expect(
      [for (final r in requests.skip(1)) '${r.method} ${r.path}'],
      [
        'POST /api/v1/bookings/b-1/withdraw',
        'POST /api/v1/bookings/b-1/cancel',
      ],
    );
    expect(withdrawn.status, BookingStatus.withdrawn);
    expect(cancelled.status, BookingStatus.cancelRequested);
  });

  test('staff list pending bookings and decide one', () async {
    final (api, requests) = _api(
      (path) => path.endsWith('/status')
          ? {
              'id': 'b-1',
              'status': 'Approved',
              'decidedAt': '21122026 10:00:00',
            }
          : {
              'items': [
                {
                  'id': 'b-1',
                  'status': 'Requested',
                  'member': _coach,
                  'serviceName': 'Spin',
                  'startsAt': '22122026 15:00:00',
                  'localDate': '22122026',
                  'localStartTime': '18:00',
                  'coachName': 'Maya',
                  'note': null,
                  'decidedByName': null,
                  'decidedAt': null,
                },
              ],
              'page': 1,
              'pageSize': 20,
              'totalCount': 1,
              'totalPages': 1,
            },
    );

    final page = await api.staffBookings(
      status: BookingStatus.requested,
      from: const GymDate(2026, 12, 21),
    );
    final decision = await api.setStatus(
      'b-1',
      BookingStatus.approved,
      note: 'See you',
    );

    expect(requests.first.queryParameters, {
      'status': 'Requested',
      'from': '21122026',
    });
    expect(page.items.single.decidedAtUtc, isNull);
    expect(page.hasNextPage, isFalse);
    expect(requests.last.method, 'PUT');
    expect(requests.last.path, '/api/v1/bookings/b-1/status');
    expect(jsonDecode(requests.last.data as String), {
      'status': 'Approved',
      'note': 'See you',
    });
    expect(decision.decidedAtUtc, DateTime.utc(2026, 12, 21, 10));
  });

  test('a booking status the app does not know yet is kept', () async {
    final (api, _) = _api(
      (_) => {
        'items': [_myBooking(status: 'OnHold')],
        'nextCursor': null,
      },
    );

    final status = (await api.myBookings()).items.single.status;

    expect(status, isA<BookingStatusUnknown>());
    expect((status as BookingStatusUnknown).rawValue, 'OnHold');
  });
}
