import 'dart:convert';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/shop_api.dart';

import 'support/fake_http.dart';

Map<String, Object?> _reservation({
  String status = 'Reserved',
  String? collectedAt,
}) => {
  'id': 'r-1',
  'reservationNumber': 'R-0042',
  'itemId': 'i-1',
  'itemName': 'Protein bar',
  'photoUrl': null,
  'quantity': 2,
  'status': status,
  'payWith': 'Points',
  'pointsSpent': 300,
  'amountDue': 0,
  'reservedAt': '21122026 08:00:00',
  'expiresAt': '22122026 08:00:00',
  'canCancel': true,
  'userId': 'u-1',
  'memberName': 'Layla',
  'handledByName': null,
  'collectedAt': collectedAt,
};

(ShopApi, FakeHttpAdapter) _api(Object? Function(String path) payload) {
  final adapter = FakeHttpAdapter(
    (request) => jsonBody(200, ok(payload(request.path))),
  );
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
  return (container.read(shopApiProvider), adapter);
}

void main() {
  test('items come back as an offset page', () async {
    final (api, adapter) = _api(
      (_) => {
        'items': [
          {
            'id': 'i-1',
            'categoryId': 'c-1',
            'name': 'Protein bar',
            'photoUrl': null,
            'price': 2.5,
            'pointsPrice': 150,
            'isInStock': true,
            'isActive': true,
          },
        ],
        'page': 1,
        'pageSize': 20,
        'totalCount': 21,
        'totalPages': 2,
      },
    );

    final page = await api.items(categoryId: 'c-1', page: 1, pageSize: 20);

    expect(adapter.requests.single.path, '/api/v1/shop/items');
    expect(adapter.requests.single.queryParameters['categoryId'], 'c-1');
    expect(page.items.single.price, 2.5);
    expect(page.totalCount, 21);
    expect(page.hasNextPage, isTrue);
  });

  test(
    'a reservation sends its body, and a retry sends the same Idempotency-Key',
    () async {
      final (api, adapter) = _api(
        (_) => {
          'id': 'r-1',
          'reservationNumber': 'R-0042',
          'status': 'Reserved',
          'reservedAt': '21122026 08:00:00',
          'expiresAt': '22122026 08:00:00',
          'pointsSpent': 300,
          'amountDue': 0,
          'balance': 1200,
        },
      );

      final created = await api.reserve(
        itemId: 'i-1',
        quantity: 2,
        payWith: PayWith.points,
        idempotencyKey: 'key-1',
      );
      await api.reserve(
        itemId: 'i-1',
        quantity: 2,
        payWith: PayWith.points,
        idempotencyKey: 'key-1',
      );

      final [first, second] = adapter.requests;
      expect(first.method, 'POST');
      expect(first.path, '/api/v1/shop/reservations');
      expect(first.headers['Idempotency-Key'], 'key-1');
      expect(jsonDecode(first.data as String), {
        'itemId': 'i-1',
        'quantity': 2,
        'payWith': 'Points',
      });
      expect(second.headers['Idempotency-Key'], 'key-1');
      expect(created.status, ReservationStatus.reserved);
      expect(created.expiresAtUtc, DateTime.utc(2026, 12, 22, 8));
    },
  );

  test('my reservations come back as a cursor page', () async {
    final (api, adapter) = _api(
      (_) => {
        'items': [_reservation()],
        'nextCursor': 'next',
      },
    );

    final page = await api.myReservations(view: ReservationView.active);

    expect(adapter.requests.single.path, '/api/v1/me/shop-reservations');
    expect(adapter.requests.single.queryParameters['view'], 'Active');
    expect(page.items.single.reservedAtUtc, DateTime.utc(2026, 12, 21, 8));
    expect(page.hasMore, isTrue);
  });

  test('staff list and fulfil reservations', () async {
    final (api, adapter) = _api(
      (path) => path.endsWith('/fulfil')
          ? {
              'id': 'r-1',
              'status': 'Collected',
              'collectedAt': '21122026 09:15:00',
            }
          : {
              'items': [_reservation()],
              'page': 1,
              'pageSize': 20,
              'totalCount': 1,
              'totalPages': 1,
            },
    );

    final page = await api.staffReservations(
      status: ReservationStatus.reserved,
    );
    final done = await api.fulfil('r-1');

    expect(adapter.requests.first.queryParameters['status'], 'Reserved');
    expect(page.items.single.memberName, 'Layla');
    expect(page.items.single.collectedAtUtc, isNull);
    expect(adapter.requests.last.path, '/api/v1/shop/reservations/r-1/fulfil');
    expect(done.status, ReservationStatus.collected);
    expect(done.collectedAtUtc, DateTime.utc(2026, 12, 21, 9, 15));
  });

  test('a status the app does not know yet is kept, not refused', () async {
    final (api, _) = _api(
      (_) => {
        'items': [_reservation(status: 'OnHold')],
        'nextCursor': null,
      },
    );

    final page = await api.myReservations();

    final status = page.items.single.status;
    expect(status, isA<ReservationStatusUnknown>());
    expect((status as ReservationStatusUnknown).rawValue, 'OnHold');
  });
}
