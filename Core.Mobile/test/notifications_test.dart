import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/notifications/notifications_models.dart';
import 'package:gymhive/features/notifications/notifications_providers.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/notifications_api.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

Map<String, Object?> _row(String id, {String? link, bool isRead = false}) => {
  'id': id,
  'notificationId': 'n-$id',
  'title': 'Title $id',
  'body': 'Body of $id',
  'type': 1,
  'icon': null,
  'link': link,
  'metadata': null,
  'isRead': isRead,
  'readAt': null,
  'isArchived': false,
  'deliveredAt': '20122026 19:30:00',
  'expiresAt': null,
};

Map<String, Object?> _page(
  List<Map<String, Object?>> items, {
  int page = 1,
  int totalPages = 1,
}) => {
  'items': items,
  'totalCount': items.length,
  'unreadCount': items.where((row) => row['isRead'] == false).length,
  'page': page,
  'pageSize': 20,
  'totalPages': totalPages,
};

/// Opens the notifications page of the whole app over a fake network.
Future<ProviderContainer> _open(
  WidgetTester tester,
  ResponseBody Function(RequestOptions request) respond, {
  String language = 'en',
  FakeHttpAdapter? adapter,
}) async {
  final container = ProviderContainer(
    overrides: [
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => language,
          adapter: adapter ?? FakeHttpAdapter(respond),
        ),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  container.read(routerProvider).go(AppRoutes.notifications);
  await tester.pumpAndSettle();
  return container;
}

/// Lists [rows] and accepts every change.
ResponseBody Function(RequestOptions) _server(
  List<Map<String, Object?>> rows,
) =>
    (request) =>
        jsonBody(200, ok(request.method == 'GET' ? _page(rows) : null));

/// Answers page 1 at once and holds page 2 until the test completes it.
class _SlowSecondPage implements NotificationsApi {
  final second = Completer<NotificationPageResponse>();

  @override
  Future<NotificationPageResponse> inbox({
    InboxFilter filter = InboxFilter.all,
    NotificationType? type,
    int? page,
    int? pageSize,
  }) async => page == 1
      // A full first page, so that the next one asked for is the second.
      ? NotificationPageResponse.fromJson(
          _page([
            for (var i = 0; i < 20; i++) _row('${filter.name}$i'),
          ], totalPages: 2),
        )
      : second.future;

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

String _location(ProviderContainer container) =>
    container.read(routerProvider).routerDelegate.currentConfiguration.uri.path;

void main() {
  test('only booking and post links open a page', () {
    expect(inboxDestination('/bookings/b1'), AppRoutes.booking('b1'));
    expect(inboxDestination('gymhive://app/posts/p1'), AppRoutes.post('p1'));
    expect(inboxDestination(null), isNull);
    expect(inboxDestination('https://example.com/bookings/b1'), isNull);
    expect(inboxDestination('/bookings/../settings'), isNull);
    expect(inboxDestination('/settings'), isNull);
  });

  test('days are counted on the calendar', () {
    final now = DateTime(2026, 3, 1, 0, 30);
    expect(inboxDayOf(DateTime(2026, 3, 1, 0, 1), now), InboxDay.today);
    expect(inboxDayOf(DateTime(2026, 2, 28, 0, 1), now), InboxDay.yesterday);
    expect(inboxDayOf(DateTime(2026, 2, 27, 23, 59), now), InboxDay.earlier);
  });

  testWidgets('tapping a booking notification marks it read and opens it', (
    tester,
  ) async {
    final adapter = FakeHttpAdapter(
      _server([_row('a', link: '/bookings/b1'), _row('b')]),
    );
    final app = await _open(tester, adapter.respond, adapter: adapter);
    expect(find.text('Unread (2)'), findsOneWidget);

    await tester.tap(find.text('Title a'));
    await tester.pumpAndSettle();

    expect(_location(app), AppRoutes.booking('b1'));
    expect(
      adapter.requests.where((r) => r.method == 'PUT').single.path,
      '/api/v1/Notifications/a/read',
    );
  });

  testWidgets('a notification with no link is only marked read', (
    tester,
  ) async {
    final app = await _open(tester, _server([_row('a'), _row('b')]));

    await tester.tap(find.text('Title a'));
    await tester.pumpAndSettle();

    expect(_location(app), AppRoutes.notifications);
    expect(find.text('Unread (1)'), findsOneWidget);
  });

  testWidgets('a refused read goes back to unread and says so', (tester) async {
    await _open(
      tester,
      (request) => request.method == 'GET'
          ? jsonBody(200, ok(_page([_row('a')])))
          : emptyBody(500),
    );

    await tester.tap(find.text('Title a'));
    await tester.pumpAndSettle();

    expect(find.text('Unread (1)'), findsOneWidget);
    expect(find.textContaining("Couldn't update"), findsOneWidget);
  });

  testWidgets('mark all read sends one request and reads the list again', (
    tester,
  ) async {
    var read = false;
    final adapter = FakeHttpAdapter((request) {
      if (request.method == 'PUT') {
        read = true;
        return jsonBody(200, ok(null));
      }
      return jsonBody(200, ok(_page([_row('a', isRead: read)])));
    });
    await _open(tester, adapter.respond, adapter: adapter);

    await tester.tap(find.text('Mark all read'));
    await tester.pumpAndSettle();

    expect(find.text('Mark all read'), findsNothing);
    expect(find.text('Unread'), findsOneWidget);
    expect(adapter.requestsAfterHome.map((r) => r.method), [
      'GET',
      'PUT',
      'GET',
    ]);
  });

  testWidgets('load more adds the next page without repeating rows', (
    tester,
  ) async {
    // A full first page, as the server sends when there is another.
    final first = [for (var i = 0; i < 20; i++) _row('r$i')];
    final adapter = FakeHttpAdapter(
      (request) => jsonBody(
        200,
        ok(
          request.queryParameters['page'] == 1
              ? _page(first, totalPages: 2)
              : _page([first.last, _row('b')], totalPages: 2, page: 2),
        ),
      ),
    );
    await _open(tester, adapter.respond, adapter: adapter);
    final list = find.byType(Scrollable).last;

    await tester.scrollUntilVisible(
      find.text('Load more'),
      500,
      scrollable: list,
    );
    await tester.tap(find.text('Load more'));
    await tester.pumpAndSettle();
    await tester.scrollUntilVisible(
      find.text('Title b'),
      200,
      scrollable: list,
    );

    expect(adapter.requests.last.queryParameters['page'], 2);
    expect(find.text('Title r19'), findsOneWidget);
    expect(find.text('Load more'), findsNothing);
  });

  testWidgets('the unread tab asks the server for unread ones', (tester) async {
    final adapter = FakeHttpAdapter(_server([]));
    await _open(tester, adapter.respond, adapter: adapter);
    expect(find.text('No notifications'), findsOneWidget);

    await tester.tap(find.text('Unread'));
    await tester.pumpAndSettle();

    expect(adapter.requests.last.queryParameters['filter'], 'Unread');
    expect(find.text('No unread notifications'), findsOneWidget);
  });

  testWidgets('a failed load can be retried', (tester) async {
    var fail = true;
    await _open(
      tester,
      (_) => fail ? emptyBody(500) : jsonBody(200, ok(_page([_row('a')]))),
    );
    fail = false;

    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();

    expect(find.text('Title a'), findsOneWidget);
  });

  testWidgets('fits a small Arabic phone with large text', (tester) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = const Size(320, 640);
    tester.platformDispatcher.textScaleFactorTestValue = 1.5;
    addTearDown(tester.view.reset);
    addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);

    await _open(tester, _server([_row('a'), _row('b')]), language: 'ar');

    expect(tester.takeException(), isNull);
    expect(find.text('تعليم الكل كمقروء'), findsOneWidget);
  });

  final changes = <String, void Function(ProviderContainer)>{
    'tab': (c) =>
        c.read(inboxFilterProvider.notifier).select(InboxFilter.unread),
    'gym': (c) => c.read(activeGymIdProvider.notifier).set('g2'),
  };
  for (final MapEntry(key: what, value: change) in changes.entries) {
    for (final fails in [false, true]) {
      final how = fails ? 'failing' : 'arriving';
      test('a page $how after a $what change is dropped', () async {
        final api = _SlowSecondPage();
        final container = ProviderContainer(
          overrides: [notificationsApiProvider.overrideWithValue(api)],
        );
        addTearDown(container.dispose);
        container.listen(inboxProvider, (_, _) {});
        await container.read(inboxProvider.future);
        final more = container.read(inboxProvider.notifier).loadMore();

        change(container);
        final fresh = await container.read(inboxProvider.future);
        fails
            ? api.second.completeError(
                const ApiException(kind: ApiFailureKind.network),
              )
            : api.second.complete(
                NotificationPageResponse.fromJson(
                  _page([_row('old')], page: 2, totalPages: 2),
                ),
              );

        // True: there is nothing to tell the member.
        expect(await more, isTrue);
        final inbox = container.read(inboxProvider).requireValue;
        expect(inbox.items, fresh.items);
        expect(inbox.isLoadingMore, isFalse);
      });
    }
  }
}
