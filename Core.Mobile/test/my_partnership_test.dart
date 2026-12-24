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

const _me = <String, Object?>{
  'userId': 'me',
  'firstName': 'Layla',
  'lastName': 'Test',
  'displayName': 'Layla Test',
  'avatarUrl': null,
  'username': 'layla',
  'memberNumber': 'M1',
  'bio': null,
  'goals': null,
  'experienceLevel': null,
  'preferredTimes': <Object?>[],
  'dateOfBirth': null,
  'gender': null,
  'levelName': 'Regular',
  'lookingForPartner': true,
  'showOnLeaderboard': true,
  'pushEnabled': true,
  'inAppEnabled': true,
};

Map<String, Object?> _partnership({String status = 'Active'}) => {
  'id': 'p1',
  'partner': {'userId': 'u1', 'displayName': 'Marcus Vance', 'avatarUrl': null},
  'status': status,
  'startedAt': '15112026 10:00:00',
  'endedAt': status == 'Ended' ? '20112026 10:00:00' : null,
  'conversationId': 'c1',
};

ResponseBody _list(List<Object?> items) => jsonBody(200, ok({'items': items}));

Future<FakeHttpAdapter> _open(
  WidgetTester tester,
  ResponseBody Function(RequestOptions request) respond, {
  String locale = 'en',
  String id = 'p1',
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
  container.read(routerProvider).go(AppRoutes.partnership(id));
  await tester.pumpAndSettle();
  return adapter;
}

void main() {
  testWidgets('shows the partner, the start date and the buddy bonus', (
    tester,
  ) async {
    await _open(tester, (_) => _list([_partnership()]));

    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.textContaining('Started Nov 15, 2026'), findsOneWidget);
    expect(find.text('Active'), findsOneWidget);
    expect(find.text('Same-day buddy bonus'), findsOneWidget);
    expect(find.text('Open partner chat'), findsOneWidget);
  });

  testWidgets('names both partners when my own name is known', (tester) async {
    await _open(
      tester,
      (request) => request.path.endsWith('/me/profile')
          ? jsonBody(200, ok(_me))
          : _list([_partnership()]),
    );

    expect(find.text('Layla Test & Marcus Vance'), findsOneWidget);
  });

  testWidgets('the confirm sheet offers to keep it active', (tester) async {
    await _open(tester, (_) => _list([_partnership()]));

    await tester.tap(find.text('End partnership'));
    await tester.pumpAndSettle();

    expect(find.text('End training partnership?'), findsOneWidget);
    expect(find.text('Keep active'), findsOneWidget);
  });

  testWidgets('ending asks first, then shows the ended state', (tester) async {
    final adapter = await _open(
      tester,
      (request) => request.method == 'GET'
          ? _list([_partnership()])
          : jsonBody(
              200,
              ok({
                'id': 'p1',
                'status': 'Ended',
                'endedAt': '21122026 10:00:00',
              }),
            ),
    );

    await tester.tap(find.text('End partnership'));
    await tester.pumpAndSettle();
    expect(adapter.requests.where((r) => r.method == 'POST'), isEmpty);

    await tester.tap(find.text('End partnership').last);
    await tester.pumpAndSettle();

    expect(
      adapter.requests.where((r) => r.method == 'POST').single.path,
      '/api/v1/partnerships/p1/end',
    );
    expect(find.text('Ended'), findsOneWidget);
    expect(find.textContaining('read-only'), findsOneWidget);
    expect(
      find.textContaining('discover new training partners'),
      findsOneWidget,
    );
    expect(find.text('End partnership'), findsNothing);
  });

  testWidgets('an ended partnership cannot be ended again', (tester) async {
    await _open(tester, (_) => _list([_partnership(status: 'Ended')]));

    expect(find.text('Ended'), findsOneWidget);
    expect(find.text('End partnership'), findsNothing);
    expect(find.text('Open partner chat'), findsOneWidget);
  });

  testWidgets('a partnership that is not in the list says so', (tester) async {
    await _open(tester, (_) => _list([_partnership()]), id: 'nope');

    expect(find.text('Partnership not found'), findsOneWidget);
  });

  testWidgets('a failed end keeps the partnership and says so', (tester) async {
    await _open(
      tester,
      (request) =>
          request.method == 'GET' ? _list([_partnership()]) : emptyBody(500),
    );

    await tester.tap(find.text('End partnership'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('End partnership').last);
    await tester.pumpAndSettle();

    expect(find.text('That did not work. Try again.'), findsOneWidget);
    expect(find.text('End partnership'), findsOneWidget);
  });

  testWidgets('with the feature off no request is made', (tester) async {
    final adapter = await _open(
      tester,
      (_) => _list([]),
      switches: const FeatureSwitches(off: {FeatureKeys.trainTogether}),
    );

    expect(adapter.requestsAfterHome, isEmpty);
    expect(find.text('Coming soon'), findsOneWidget);
  });

  testWidgets('works in Arabic with Western digits', (tester) async {
    await _open(tester, (_) => _list([_partnership()]), locale: 'ar');

    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.textContaining(RegExp('[٠-٩]')), findsNothing);
    expect(tester.takeException(), isNull);
  });
}
