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

Map<String, Object?> _profile({
  bool looking = true,
  bool partner = false,
  String? bio = 'Early riser.',
  List<Object?>? badges,
}) => {
  'userId': 'u1',
  'displayName': 'Marcus Vance',
  'avatarUrl': null,
  'bio': bio,
  'goals': 'Run a half marathon',
  'experienceLevel': 'Intermediate',
  'preferredTimes': [
    {'day': 'Monday', 'from': '18:00', 'to': '19:30'},
  ],
  'lookingForPartner': looking,
  'level': {'number': 3, 'name': 'Regular', 'minLifetimePoints': 500},
  'badges':
      badges ??
      [
        {
          'code': 'first',
          'name': 'First check-in',
          'iconKey': 'star',
          'awardedAt': '01122026 10:00:00',
        },
      ],
  'isPartner': partner,
  'conversationId': partner ? 'c1' : null,
};

Future<FakeHttpAdapter> _open(
  WidgetTester tester,
  ResponseBody Function(RequestOptions) respond, {
  String locale = 'en',
  FeatureSwitches switches = const FeatureSwitches(),
}) async {
  tester.view.physicalSize = const Size(400, 1800);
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
  container.read(routerProvider).go(AppRoutes.member('u1'));
  await tester.pumpAndSettle();
  return adapter;
}

void main() {
  testWidgets('shows the public fields, level and badges', (tester) async {
    final adapter = await _open(tester, (_) => jsonBody(200, ok(_profile())));

    expect(
      adapter.requestsAfterHome.single.path,
      '/api/v1/gyms/mine/members/u1/profile',
    );
    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.text('Early riser.'), findsOneWidget);
    expect(find.text('Looking for a training partner'), findsOneWidget);
    expect(find.text('Run a half marathon'), findsOneWidget);
    expect(find.text('Intermediate'), findsOneWidget);
    expect(find.textContaining('6:00'), findsOneWidget);
    expect(find.text('Level 3 · Regular'), findsOneWidget);
    expect(find.text('First check-in'), findsOneWidget);
  });

  testWidgets('a member who is not a partner can only be asked', (
    tester,
  ) async {
    await _open(tester, (_) => jsonBody(200, ok(_profile())));

    expect(find.text('Train together'), findsOneWidget);
    expect(find.text('Message'), findsNothing);
  });

  testWidgets('a partner can be messaged, not asked again', (tester) async {
    await _open(tester, (_) => jsonBody(200, ok(_profile(partner: true))));

    expect(find.text('Message'), findsOneWidget);
    expect(find.text('Train together'), findsNothing);
  });

  testWidgets('a member who is not looking cannot be asked', (tester) async {
    await _open(
      tester,
      (_) => jsonBody(200, ok(_profile(looking: false, bio: null, badges: []))),
    );

    expect(find.text('Train together'), findsNothing);
    expect(find.text('Looking for a training partner'), findsNothing);
    expect(find.text('No badges yet'), findsOneWidget);
  });

  testWidgets('a member who is not in this gym says so', (tester) async {
    await _open(
      tester,
      (_) => jsonBody(404, {'status': false, 'code': 'Member.NotFound'}),
    );

    expect(find.text('Member not found'), findsOneWidget);
  });

  testWidgets('works in Arabic with Western digits', (tester) async {
    await _open(tester, (_) => jsonBody(200, ok(_profile())), locale: 'ar');

    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.textContaining(RegExp('[٠-٩]')), findsNothing);
    expect(tester.takeException(), isNull);
  });
}
