import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/notifications_api.dart';

import 'support/fake_http.dart';

Map<String, Object?> _row({String? readAt}) => {
  'id': 'row-1',
  'notificationId': 'n-1',
  'title': 'Session confirmed',
  'body': 'Your session on Monday is confirmed.',
  'type': 1,
  'icon': null,
  'link': null,
  'metadata': null,
  'isRead': readAt != null,
  'readAt': readAt,
  'isArchived': false,
  'deliveredAt': '20122026 19:30:00',
  'expiresAt': null,
};

NotificationsApi _apiWith(FakeHttpAdapter adapter) {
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
  return container.read(notificationsApiProvider);
}

(NotificationsApi, FakeHttpAdapter) _api(
  Object? Function(String path) payload,
) {
  final adapter = FakeHttpAdapter(
    (request) => jsonBody(200, ok(payload(request.path))),
  );
  return (_apiWith(adapter), adapter);
}

void main() {
  test('inbox reads a page and its unread count', () async {
    final (api, adapter) = _api(
      (_) => {
        'items': [_row(), _row(readAt: '20122026 20:00:00')],
        'totalCount': 2,
        'unreadCount': 1,
        'page': 1,
        'pageSize': 20,
        'totalPages': 1,
      },
    );

    final page = await api.inbox(
      filter: InboxFilter.unread,
      page: 1,
      pageSize: 20,
    );

    final request = adapter.requests.single;
    expect(request.method, 'GET');
    expect(request.path, '/api/v1/Notifications');
    expect(request.queryParameters, {
      'filter': 'Unread',
      'page': 1,
      'pageSize': 20,
    });
    expect(page.unreadCount, 1);
    expect(page.items.first.title, 'Session confirmed');
    expect(page.items.first.type.value, 1);
    expect(page.items.first.deliveredAtUtc, DateTime.utc(2026, 12, 20, 19, 30));
    expect(page.items.first.readAtUtc, isNull);
    expect(page.items.last.readAtUtc, DateTime.utc(2026, 12, 20, 20));
  });

  test(
    'unread count, read, read all, archive and delete call their routes',
    () async {
      final (api, adapter) = _api(
        (path) => path.endsWith('unread-count') ? 3 : null,
      );

      expect(await api.unreadCount(), 3);
      await api.markRead('row-1');
      await api.markAllRead();
      await api.archive('row-1');
      await api.delete('row-1');

      expect(
        [
          for (final request in adapter.requests)
            '${request.method} ${request.path}',
        ],
        [
          'GET /api/v1/Notifications/unread-count',
          'PUT /api/v1/Notifications/row-1/read',
          'PUT /api/v1/Notifications/read-all',
          'PUT /api/v1/Notifications/row-1/archive',
          'DELETE /api/v1/Notifications/row-1',
        ],
      );
    },
  );

  test('a failure arrives as an ApiException', () async {
    final adapter = FakeHttpAdapter(
      (_) => jsonBody(404, {
        'status': false,
        'message': 'Notification not found.',
        'code': 'Notification.NotFound',
      }),
    );
    final api = _apiWith(adapter);

    await expectLater(
      api.markRead('missing'),
      throwsA(
        isA<ApiException>().having(
          (e) => e.code,
          'code',
          'Notification.NotFound',
        ),
      ),
    );
  });
}
