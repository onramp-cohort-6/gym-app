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

Map<String, Object?> _suggestion(String id, String name) => {
  'id': id,
  'userId': 'u-$id',
  'displayName': name,
  'avatarUrl': null,
  'goals': 'Run a half marathon',
  'experienceLevel': 'Intermediate',
  'preferredTimes': [
    {'day': 'Monday', 'from': '18:00', 'to': '19:30'},
  ],
  'explanation': 'You both train on Monday evenings.',
  'sharedFactors': ['Same evenings'],
};

ResponseBody _list(List<Object?> items) => jsonBody(200, ok({'items': items}));

Future<FakeHttpAdapter> _open(
  WidgetTester tester,
  ResponseBody Function(RequestOptions) respond, {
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
  container.read(routerProvider).go(AppRoutes.buddies);
  await tester.pumpAndSettle();
  return adapter;
}

void main() {
  testWidgets('shows who, why and what is shared', (tester) async {
    final adapter = await _open(
      tester,
      (_) => _list([_suggestion('s1', 'Marcus Vance')]),
    );

    expect(adapter.requestsAfterHome.single.path, '/api/v1/buddy-suggestions');
    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.text('You both train on Monday evenings.'), findsOneWidget);
    expect(find.text('Same evenings'), findsOneWidget);
    expect(find.textContaining('6:00'), findsOneWidget);
    expect(find.text('View profile'), findsOneWidget);
    expect(find.text('Train together'), findsOneWidget);
  });

  testWidgets('says what the matches are based on and opens preferences', (
    tester,
  ) async {
    await _open(tester, (_) => _list([_suggestion('s1', 'Marcus Vance')]));

    expect(find.textContaining('Suggestions are based on'), findsOneWidget);
    await tester.tap(find.byTooltip('Preferences'));
    await tester.pumpAndSettle();

    expect(find.text('EDIT PROFILE'), findsOneWidget);
  });

  testWidgets('Find partners has a card that leads here', (tester) async {
    final adapter = await _open(
      tester,
      (request) => request.path.endsWith('/buddy-suggestions')
          ? _list([])
          : jsonBody(200, ok({'items': <Object?>[], 'nextCursor': null})),
    );
    final container = ProviderScope.containerOf(
      tester.element(find.byType(Scaffold).last),
    );
    container.read(routerProvider).go(AppRoutes.partners);
    await tester.pumpAndSettle();

    await tester.tap(find.text('AI Buddy Suggestions'));
    await tester.pumpAndSettle();

    expect(find.text('No suggestions right now'), findsOneWidget);
    expect(adapter.requestsAfterHome, isNotEmpty);
  });

  testWidgets('dismissing removes the suggestion', (tester) async {
    final adapter = await _open(
      tester,
      (request) => request.method == 'GET'
          ? _list([_suggestion('s1', 'Marcus Vance')])
          : jsonBody(200, ok(null)),
    );

    await tester.tap(find.byTooltip('Dismiss'));
    await tester.pumpAndSettle();

    expect(
      adapter.requests.where((r) => r.method == 'POST').single.path,
      '/api/v1/buddy-suggestions/s1/dismiss',
    );
    expect(find.text('Marcus Vance'), findsNothing);
    expect(find.text('No suggestions right now'), findsOneWidget);
  });

  testWidgets('a failed dismiss keeps it and says so', (tester) async {
    await _open(
      tester,
      (request) => request.method == 'GET'
          ? _list([_suggestion('s1', 'Marcus Vance')])
          : emptyBody(500),
    );

    await tester.tap(find.byTooltip('Dismiss'));
    await tester.pumpAndSettle();

    expect(find.text('That did not work. Try again.'), findsOneWidget);
    expect(find.text('Marcus Vance'), findsOneWidget);
  });

  testWidgets('with buddy matching off no request is made', (tester) async {
    final adapter = await _open(
      tester,
      (_) => _list([]),
      switches: const FeatureSwitches(off: {FeatureKeys.buddyMatching}),
    );

    expect(adapter.requestsAfterHome, isEmpty);
    expect(find.text('Coming soon'), findsOneWidget);
  });

  testWidgets('works in Arabic with Western digits', (tester) async {
    await _open(
      tester,
      (_) => _list([_suggestion('s1', 'Marcus Vance')]),
      locale: 'ar',
    );

    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.textContaining(RegExp('[٠-٩]')), findsNothing);
    expect(tester.takeException(), isNull);
  });
}
