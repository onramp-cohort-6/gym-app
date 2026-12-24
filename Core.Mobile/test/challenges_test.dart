import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

const _path = '/api/v1/challenges';

Map<String, Object?> _row(String id, {String? status, bool joined = false}) => {
  'id': id,
  'title': 'Challenge $id',
  'coverUrl': null,
  'startsAt': '01122026 00:00:00',
  'endsAt': '20122026 12:00:00',
  'status': status ?? 'Active',
  'participantCount': 37,
  'joined': joined,
};

ResponseBody _respond(RequestOptions request) {
  if (request.path != _path) return jsonBody(500, null);
  final isEnded = request.queryParameters['status'] == 'Ended';
  return jsonBody(
    200,
    ok({
      'items': isEnded
          ? [_row('old', status: 'Ended', joined: true)]
          : [_row('a', joined: true), _row('b')],
    }),
  );
}

Future<(ProviderContainer, FakeHttpAdapter)> _open(
  WidgetTester tester,
  String route,
  ResponseBody Function(RequestOptions request) respond, {
  String language = 'en',
  Size size = const Size(400, 1800),
  FeatureSwitches switches = const FeatureSwitches(),
}) async {
  tester.view.physicalSize = size;
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = FakeHttpAdapter(respond);
  final container = ProviderContainer(
    overrides: [
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => language,
          adapter: adapter,
        ),
      ),
      featureSwitchesProvider.overrideWithValue(switches),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  container.read(routerProvider).go(route);
  await tester.pumpAndSettle();
  return (container, adapter);
}

void main() {
  testWidgets('the tabs show active, joined and ended challenges', (
    tester,
  ) async {
    await _open(tester, AppRoutes.challenges, _respond);
    Finder tab(String label) =>
        find.descendant(of: find.byType(AppTabs), matching: find.text(label));

    expect(find.text('Challenge a'), findsOneWidget);
    expect(find.text('Challenge b'), findsOneWidget);
    expect(find.text('37 members'), findsNWidgets(2));

    await tester.tap(tab('Joined'));
    await tester.pumpAndSettle();
    expect(find.text('Challenge a'), findsOneWidget);
    expect(find.text('Challenge b'), findsNothing);

    await tester.tap(tab('Ended'));
    await tester.pumpAndSettle();
    expect(find.text('Challenge old'), findsOneWidget);
    expect(find.text('Ended Dec 20'), findsOneWidget);
  });

  testWidgets('a card opens the challenge and back returns', (tester) async {
    final (container, _) = await _open(tester, AppRoutes.challenges, _respond);
    await tester.tap(find.text('Challenge b'));
    await tester.pumpAndSettle();
    expect(
      container.read(routerProvider).state.uri.path,
      AppRoutes.challenge('b'),
    );
    await tester.pageBack();
    await tester.pumpAndSettle();
    expect(find.text('Challenge a'), findsOneWidget);
  });

  testWidgets('a gym switch reads the list again', (tester) async {
    final (container, adapter) = await _open(
      tester,
      AppRoutes.challenges,
      _respond,
    );
    int reads() => adapter.requests.where((r) => r.path == _path).length;
    expect(reads(), 1);
    container.read(activeGymIdProvider.notifier).set('g2');
    await tester.pump();
    expect(find.text('Challenge a'), findsNothing);
    await tester.pumpAndSettle();
    expect(reads(), 2);
  });

  testWidgets('with the feature off no request is made', (tester) async {
    final (_, adapter) = await _open(
      tester,
      AppRoutes.challenges,
      _respond,
      switches: const FeatureSwitches(off: {FeatureKeys.challenges}),
    );
    expect(adapter.requests.where((r) => r.path.startsWith(_path)), isEmpty);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('the list fits a small phone with large text ($language)', (
      tester,
    ) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.5;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await _open(
        tester,
        AppRoutes.challenges,
        _respond,
        language: language,
        size: const Size(320, 640),
      );
      for (var i = 0; i < 6; i++) {
        await tester.drag(find.byType(ListView).last, const Offset(0, -400));
        await tester.pumpAndSettle();
      }
      expect(tester.takeException(), isNull);
    });
  }
}
