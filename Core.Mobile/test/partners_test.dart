import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

Map<String, Object?> _row(
  String id,
  String name, {
  String state = 'None',
  String? canRequestFrom,
}) => {
  'userId': id,
  'displayName': name,
  'avatarUrl': null,
  'goals': 'Bench 100 kg.',
  'experienceLevel': 'Advanced',
  'preferredTimes': [
    {'day': 'Monday', 'from': '18:00', 'to': '19:30'},
    {'day': 'Wednesday', 'from': '18:00', 'to': '19:30'},
  ],
  'requestState': state,
  'canRequestFrom': canRequestFrom,
};

ResponseBody _page(List<Object?> items, {String? next}) =>
    jsonBody(200, ok({'items': items, 'nextCursor': next}));

Future<(ProviderContainer, FakeHttpAdapter)> _open(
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
  container.read(routerProvider).go(AppRoutes.partners);
  await tester.pumpAndSettle();
  return (container, adapter);
}

Iterable<RequestOptions> _searches(FakeHttpAdapter adapter) =>
    adapter.requests.where((r) => r.path == '/api/v1/partners/search');

Map<String, Object?> _incoming(String id, String status) => {
  'id': id,
  'userId': 'u-$id',
  'displayName': 'Asker $id',
  'avatarUrl': null,
  'message': null,
  'suggestedTime': null,
  'status': status,
  'createdAt': '20122026 10:00:00',
  'expiresAt': '27122026 10:00:00',
  'canRequestFrom': null,
};

void main() {
  testWidgets('each member is marked open to a partner', (tester) async {
    await _open(tester, (_) => _page([_row('u1', 'Marcus Vance')]));

    expect(find.text('Open'), findsOneWidget);
  });

  testWidgets('the Requests button counts the ones waiting for an answer', (
    tester,
  ) async {
    await _open(
      tester,
      (request) => request.path == '/api/v1/partner-requests'
          ? _page([
              _incoming('1', 'Pending'),
              _incoming('2', 'Pending'),
              _incoming('3', 'Declined'),
            ])
          : _page([]),
    );

    final button = find.ancestor(
      of: find.text('Requests'),
      matching: find.byType(TextButton),
    );
    expect(
      find.descendant(of: button, matching: find.text('2')),
      findsOneWidget,
    );
  });

  testWidgets('each time chip says which time it searches for', (tester) async {
    await _open(tester, (_) => _page([]));

    final parts = {'Morning': 8, 'Afternoon': 14, 'Evening': 18};
    for (final MapEntry(key: part, value: hour) in parts.entries) {
      final time = DateFormat.jm('en').format(DateTime.utc(2026, 1, 5, hour));
      expect(find.text('$part · $time'), findsOneWidget);
    }
  });

  testWidgets('Back from the requests returns to the list', (tester) async {
    await _open(
      tester,
      (_) => _page([_row('u1', 'Sara Mansour', state: 'Received')]),
    );

    for (final button in ['Requests', 'Answer request']) {
      await tester.tap(find.text(button));
      await tester.pumpAndSettle();
      await tester.pageBack();
      await tester.pumpAndSettle();

      expect(find.text('Sara Mansour'), findsOneWidget, reason: button);
    }
  });

  testWidgets('no number when nothing waits or the count cannot be read', (
    tester,
  ) async {
    await _open(
      tester,
      (request) => request.path == '/api/v1/partner-requests'
          ? emptyBody(500)
          : _page([]),
    );

    final button = find.ancestor(
      of: find.text('Requests'),
      matching: find.byType(TextButton),
    );
    expect(button, findsOneWidget);
    expect(
      find.descendant(of: button, matching: find.byType(Badge)),
      findsNothing,
    );
  });

  testWidgets('shows each member with goals, level, times and the action', (
    tester,
  ) async {
    await _open(
      tester,
      (_) => _page([
        _row('u1', 'Marcus Vance'),
        _row('u2', 'Nadia Khoury', state: 'Sent'),
        _row('u3', 'Sara Mansour', state: 'Received'),
        _row(
          'u4',
          'Omar Saleh',
          state: 'Waiting',
          canRequestFrom: '26122026 10:00:00',
        ),
      ]),
    );

    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.text('Bench 100 kg. · Advanced'), findsNWidgets(4));
    expect(find.textContaining('Mon, Wed'), findsNWidgets(4));
    expect(find.text('Train together'), findsOneWidget);
    expect(find.text('Request sent'), findsOneWidget);
    expect(find.text('Answer request'), findsOneWidget);
    expect(find.textContaining('Ask again from Dec 26'), findsOneWidget);
  });

  testWidgets('the level and time filters and the search reach the API', (
    tester,
  ) async {
    final (_, adapter) = await _open(tester, (_) => _page([]));

    await tester.tap(find.text('Intermediate'));
    await tester.pumpAndSettle();
    await tester.tap(find.textContaining('Evening'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextFormField), ' Nadia ');
    await tester.pump(const Duration(milliseconds: 500));
    await tester.pumpAndSettle();

    expect(_searches(adapter).last.queryParameters, {
      'search': 'Nadia',
      'level': 'Intermediate',
      'time': '18:00',
    });
    expect(find.text('No members match'), findsOneWidget);
  });

  testWidgets('a failed load can be retried', (tester) async {
    var fail = true;
    await _open(
      tester,
      (_) => fail ? emptyBody(500) : _page([_row('u1', 'Marcus Vance')]),
    );
    expect(find.text('Try again'), findsOneWidget);

    fail = false;
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();

    expect(find.text('Marcus Vance'), findsOneWidget);
  });

  testWidgets('a server without the route shows coming soon', (tester) async {
    await _open(
      tester,
      (_) => jsonBody(501, {'status': false, 'code': 'Stub.Disabled'}),
    );

    expect(find.text('Coming soon'), findsOneWidget);
    expect(find.text('Try again'), findsNothing);
  });

  testWidgets('with the feature off no request is made', (tester) async {
    final (_, adapter) = await _open(
      tester,
      (_) => _page([]),
      switches: const FeatureSwitches(off: {FeatureKeys.trainTogether}),
    );

    expect(_searches(adapter), isEmpty);
    expect(find.text('Coming soon'), findsOneWidget);
  });

  testWidgets('load more adds the next page', (tester) async {
    final (_, adapter) = await _open(
      tester,
      (request) => request.queryParameters['cursor'] == 'c2'
          ? _page([_row('u2', 'Nadia Khoury')])
          : _page([_row('u1', 'Marcus Vance')], next: 'c2'),
    );

    await tester.tap(find.text('Load more'));
    await tester.pumpAndSettle();

    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.text('Nadia Khoury'), findsOneWidget);
    expect(find.text('Load more'), findsNothing);
    expect(_searches(adapter), hasLength(2));
  });

  testWidgets('Train together opens the request route for that member', (
    tester,
  ) async {
    final (container, _) = await _open(
      tester,
      (_) => _page([_row('u1', 'Marcus Vance')]),
    );

    await tester.tap(find.text('Train together'));
    await tester.pumpAndSettle();

    expect(
      container.read(routerProvider).state.uri.path,
      AppRoutes.trainTogether('u1'),
    );
  });

  testWidgets('works in Arabic with Western digits', (tester) async {
    await _open(
      tester,
      (_) => _page([_row('u1', 'Marcus Vance')]),
      locale: 'ar',
    );

    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.textContaining(RegExp('[٠-٩]')), findsNothing);
    expect(tester.takeException(), isNull);
  });
}
