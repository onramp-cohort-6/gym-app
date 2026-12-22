import 'dart:convert';

import 'package:dio/dio.dart' show RequestOptions;
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/check_in_api.dart';

import 'support/fake_api.dart';

Map<String, Object?> _staffRow({
  String method = 'Qr',
  String status = 'Refused',
  String? refusalReason = 'TooFar',
}) => {
  'id': 'k-1',
  'userId': 'u-1',
  'memberName': 'Layla',
  'checkedInAt': '21122026 05:30:00',
  'localDate': '21122026',
  'status': status,
  'refusalReason': refusalReason,
  'method': method,
  'distanceMeters': 420,
  'correctedByName': null,
  'correctionReason': null,
};

(CheckInApi, List<RequestOptions>) _api(Object? Function(String path) payload) {
  final (container, adapter) = fakeApiContainer(payload);
  return (container.read(checkInApiProvider), adapter.requests);
}

void main() {
  test('status reads whether the member checked in today', () async {
    final (api, requests) = _api(
      (_) => {
        'checkedInToday': true,
        'checkedInAt': '21122026 05:30:00',
        'gymLatitude': 33.89,
        'gymLongitude': 35.5,
        'radiusMeters': 150,
      },
    );

    final status = await api.status();

    expect(requests.single.path, '/api/v1/check-ins/status');
    expect(status.checkedInAtUtc, DateTime.utc(2026, 12, 21, 5, 30));
    expect(status.radiusMeters, 150);
  });

  test(
    'a check-in sends the QR token, the location and an Idempotency-Key',
    () async {
      final (api, requests) = _api(
        (_) => {
          'id': 'k-1',
          'checkedInAt': '21122026 05:30:00',
          'localDate': '21122026',
          'pointsEarned': 15,
          'breakdown': [
            {'label': 'Visit', 'points': 10},
            {'label': '4th visit bonus', 'points': 5},
          ],
          'balance': 1215,
          'weekVisits': 4,
          'weekTarget': 4,
          'streakWeeks': 3,
          'newBadges': [
            {
              'code': 'streak3',
              'name': 'Three weeks',
              'iconKey': 'flame',
              'awardedAt': '21122026 05:30:00',
            },
          ],
        },
      );

      final result = await api.checkIn(
        qrToken: 'qr-1',
        latitude: 33.89,
        longitude: 35.5,
        idempotencyKey: 'key-1',
      );
      await api.checkIn(qrToken: 'qr-1', idempotencyKey: 'key-2');

      final [first, second] = requests;
      expect(first.method, 'POST');
      expect(first.path, '/api/v1/check-ins');
      expect(first.headers['Idempotency-Key'], 'key-1');
      expect(jsonDecode(first.data as String), {
        'qrToken': 'qr-1',
        'latitude': 33.89,
        'longitude': 35.5,
      });
      expect(jsonDecode(second.data as String), {
        'qrToken': 'qr-1',
        'latitude': null,
        'longitude': null,
      });
      expect(second.headers['Idempotency-Key'], 'key-2');
      expect(result.gymDate, const GymDate(2026, 12, 21));
      expect(result.breakdown, hasLength(2));
      expect(
        result.newBadges.single.awardedAtUtc,
        DateTime.utc(2026, 12, 21, 5, 30),
      );
    },
  );

  test('my check-ins come back as a cursor page', () async {
    final (api, requests) = _api(
      (_) => {
        'items': [
          {'id': 'k-1', 'checkedInAt': '21122026 05:30:00', 'pointsEarned': 15},
        ],
        'nextCursor': 'next',
      },
    );

    final page = await api.myCheckIns(take: 20);

    expect(requests.single.path, '/api/v1/me/check-ins');
    expect(requests.single.queryParameters, {'take': 20});
    expect(page.items.single.checkedInAtUtc, DateTime.utc(2026, 12, 21, 5, 30));
    expect(page.hasMore, isTrue);
  });

  test("staff read today's check-ins for a gym-local day", () async {
    final (api, requests) = _api(
      (_) => {
        'items': [_staffRow()],
        'page': 1,
        'pageSize': 50,
        'totalCount': 1,
        'totalPages': 1,
      },
    );
    const today = GymDate(2026, 12, 21);

    final page = await api.staffCheckIns(
      from: today,
      to: today,
      status: CheckInStatus.refused,
    );

    expect(requests.single.path, '/api/v1/check-ins');
    expect(requests.single.queryParameters, {
      'from': '21122026',
      'to': '21122026',
      'status': 'Refused',
    });
    final row = page.items.single;
    expect(row.refusalReason, CheckInRefusalReason.tooFar);
    expect(row.gymDate, today);
    expect(row.checkedInAtUtc, DateTime.utc(2026, 12, 21, 5, 30));
    expect(row.method, CheckInMethod.qr);
    expect(page.totalCount, 1);
  });

  test('an accepted check-in has no refusal reason', () async {
    final (api, _) = _api(
      (_) => {
        'items': [_staffRow(status: 'Accepted', refusalReason: null)],
        'page': 1,
        'pageSize': 50,
        'totalCount': 1,
        'totalPages': 1,
      },
    );
    const today = GymDate(2026, 12, 21);

    final row = (await api.staffCheckIns(from: today, to: today)).items.single;

    expect(row.status, CheckInStatus.accepted);
    expect(row.refusalReason, isNull);
  });

  test('a check-in method the app does not know yet is kept', () async {
    final (api, _) = _api(
      (_) => {
        'items': [_staffRow(method: 'Nfc')],
        'page': 1,
        'pageSize': 50,
        'totalCount': 1,
        'totalPages': 1,
      },
    );
    const today = GymDate(2026, 12, 21);

    final method = (await api.staffCheckIns(
      from: today,
      to: today,
    )).items.single.method;

    expect(method, isA<CheckInMethodUnknown>());
    expect((method as CheckInMethodUnknown).rawValue, 'Nfc');
  });
}
