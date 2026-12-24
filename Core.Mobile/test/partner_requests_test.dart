import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

Map<String, Object?> _request(
  String id,
  String name, {
  String status = 'Pending',
  String? message,
  String? suggestedTime,
  String? canRequestFrom,
}) => {
  'id': id,
  'userId': 'u-$id',
  'displayName': name,
  'avatarUrl': null,
  'message': message,
  'suggestedTime': suggestedTime,
  'status': status,
  'createdAt': '06122026 10:00:00',
  'expiresAt': '13122026 10:00:00',
  'canRequestFrom': canRequestFrom,
};

ResponseBody _page(List<Object?> items) =>
    jsonBody(200, ok({'items': items, 'nextCursor': null}));

/// Answers the two lists, and every action with [action].
ResponseBody Function(RequestOptions) _server({
  List<Object?> incoming = const [],
  List<Object?> outgoing = const [],
  ResponseBody Function()? action,
}) => (request) {
  if (request.method == 'GET') {
    return _page(
      request.queryParameters['direction'] == 'Incoming' ? incoming : outgoing,
    );
  }
  return action!();
};

Future<FakeHttpAdapter> _open(
  WidgetTester tester,
  ResponseBody Function(RequestOptions request) respond, {
  String locale = 'en',
  FeatureSwitches switches = const FeatureSwitches(),
}) async {
  tester.view.physicalSize = const Size(400, 1400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = FakeHttpAdapter(respond);
  final container = ProviderContainer(
    overrides: [
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => locale,
          adapter: adapter,
        ),
      ),
      featureSwitchesProvider.overrideWithValue(switches),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(locale));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.partnerRequests);
  await tester.pumpAndSettle();
  return adapter;
}

Iterable<String> _posts(FakeHttpAdapter adapter) =>
    adapter.requests.where((r) => r.method == 'POST').map((r) => r.path);

void main() {
  testWidgets('shows incoming requests with message and suggested time', (
    tester,
  ) async {
    await _open(
      tester,
      _server(
        incoming: [
          _request(
            'r1',
            'Nadia Khoury',
            message: 'Morning kettlebells?',
            suggestedTime: '09122026 07:00:00',
          ),
          _request('r2', 'Marcus Vance', status: 'Accepted'),
        ],
      ),
    );

    expect(find.text('Nadia Khoury'), findsOneWidget);
    expect(find.textContaining('Sent Dec 6'), findsNWidgets(2));
    expect(find.textContaining('Expires Dec 13'), findsOneWidget);
    expect(find.textContaining('Morning kettlebells?'), findsOneWidget);
    expect(find.textContaining('Suggested:'), findsOneWidget);
    expect(find.text('Accepted'), findsOneWidget);
    expect(find.text('Accept'), findsOneWidget);
    expect(find.text('Decline'), findsOneWidget);
  });

  testWidgets('accept opens the new partnership', (tester) async {
    final adapter = await _open(
      tester,
      _server(
        incoming: [_request('r1', 'Nadia Khoury')],
        action: () =>
            jsonBody(200, ok({'partnershipId': 'p1', 'conversationId': 'c1'})),
      ),
    );

    await tester.tap(find.text('Accept'));
    await tester.pumpAndSettle();

    expect(_posts(adapter), ['/api/v1/partner-requests/r1/accept']);
    expect(find.text('MY PARTNERSHIP'), findsOneWidget);

    await tester.binding.handlePopRoute();
    await tester.pumpAndSettle();
    expect(find.text('Accepted'), findsOneWidget);
    expect(find.text('Accept'), findsNothing);
    expect(find.textContaining('now training partners'), findsOneWidget);
  });

  testWidgets('decline asks first, then marks the request declined', (
    tester,
  ) async {
    final adapter = await _open(
      tester,
      _server(
        incoming: [_request('r1', 'Nadia Khoury')],
        action: () => jsonBody(200, ok({'id': 'r1', 'status': 'Declined'})),
      ),
    );

    await tester.tap(find.text('Decline'));
    await tester.pumpAndSettle();
    expect(_posts(adapter), isEmpty);

    await tester.tap(find.text('Decline request'));
    await tester.pumpAndSettle();

    expect(_posts(adapter), ['/api/v1/partner-requests/r1/decline']);
    expect(find.text('Declined'), findsOneWidget);
  });

  testWidgets('outgoing: cancel a pending one, see the decline wait', (
    tester,
  ) async {
    final adapter = await _open(
      tester,
      _server(
        outgoing: [
          _request('r3', 'Sara Mansour'),
          _request(
            'r4',
            'Omar Haddad',
            status: 'Declined',
            canRequestFrom: '19122026 10:00:00',
          ),
        ],
        action: () => jsonBody(200, ok({'id': 'r3', 'status': 'Cancelled'})),
      ),
    );

    await tester.tap(find.text('Outgoing'));
    await tester.pumpAndSettle();
    expect(find.text('You can ask again from Dec 19.'), findsOneWidget);

    await tester.tap(find.text('Cancel request'));
    await tester.pumpAndSettle();

    expect(_posts(adapter), ['/api/v1/partner-requests/r3/cancel']);
    expect(find.text('Cancelled'), findsOneWidget);
    expect(find.text('Cancel request'), findsNothing);
  });

  testWidgets('a request that is no longer pending reloads the list', (
    tester,
  ) async {
    final adapter = await _open(
      tester,
      _server(
        incoming: [_request('r1', 'Nadia Khoury')],
        action: () => jsonBody(409, {
          'status': false,
          'code': 'Partner.RequestNotPending',
        }),
      ),
    );

    await tester.tap(find.text('Accept'));
    await tester.pumpAndSettle();

    expect(find.textContaining('no longer pending'), findsOneWidget);
    expect(
      adapter.requestsAfterHome.where((r) => r.method == 'GET'),
      hasLength(2),
    );
  });

  testWidgets('each tab has its own empty state', (tester) async {
    await _open(tester, _server());
    expect(find.text('No incoming requests'), findsOneWidget);

    await tester.tap(find.text('Outgoing'));
    await tester.pumpAndSettle();
    expect(find.text('No requests sent'), findsOneWidget);
  });

  testWidgets('a failed load can be retried', (tester) async {
    var fail = true;
    await _open(
      tester,
      (_) => fail ? emptyBody(500) : _page([_request('r1', 'Nadia Khoury')]),
    );

    fail = false;
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();

    expect(find.text('Nadia Khoury'), findsOneWidget);
  });

  testWidgets('with the feature off no request is made', (tester) async {
    final adapter = await _open(
      tester,
      (_) => _page([]),
      switches: const FeatureSwitches(off: {FeatureKeys.trainTogether}),
    );

    expect(adapter.requestsAfterHome, isEmpty);
    expect(find.text('Coming soon'), findsOneWidget);
  });

  testWidgets('works in Arabic with Western digits', (tester) async {
    await _open(
      tester,
      _server(
        incoming: [
          _request('r1', 'Nadia Khoury', suggestedTime: '09122026 07:00:00'),
        ],
      ),
      locale: 'ar',
    );

    expect(find.text('Nadia Khoury'), findsOneWidget);
    expect(find.textContaining(RegExp('[٠-٩]')), findsNothing);
    expect(tester.takeException(), isNull);
  });
}
