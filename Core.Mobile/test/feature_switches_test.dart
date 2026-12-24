import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:material_ui/material_ui.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';

/// `GET /me/policy` with every app feature on except [off].
Map<String, Object?> policy({Set<String> off = const {}}) => {
  'capabilities': <String, bool>{},
  'mfaChannels': <String>[],
  'mfaChannelRetiring': null,
  'mustVerifyEmail': false,
  'features': FeatureKeys.all.difference(off).toList(),
  'setupRequired': false,
};

FakeHttpAdapter policyAdapter(Map<String, Object?> Function() answer) =>
    FakeHttpAdapter(
      (request) => request.path == '/api/v1/me/policy'
          ? jsonBody(200, ok(answer()))
          : emptyBody(404),
    );

Future<void> openAt(
  WidgetTester tester,
  ProviderContainer container,
  String path,
) async {
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(path);
  await tester.pumpAndSettle();
}

void main() {
  test('a feature the server does not list is off', () async {
    final container = apiContainer(
      policyAdapter(() => policy(off: {FeatureKeys.shop})),
    )..listen(featureSwitchesProvider, (_, _) {});
    await pumpEventQueue();

    final switches = container.read(featureSwitchesProvider);
    expect(switches.isEnabled(FeatureKeys.shop), isFalse);
    expect(switches.isEnabled(FeatureKeys.challenges), isTrue);
  });

  test('everything is on when the policy cannot be read', () async {
    final adapter = FakeHttpAdapter((_) => emptyBody(401));
    final container = apiContainer(adapter)
      ..listen(featureSwitchesProvider, (_, _) {});
    await pumpEventQueue();

    expect(adapter.requests, hasLength(1));
    expect(container.read(featureSwitchesProvider).off, isEmpty);
  });

  test('a gym switch reads the other gym and drops the first', () async {
    var off = {FeatureKeys.shop};
    final container = apiContainer(policyAdapter(() => policy(off: off)))
      ..listen(featureSwitchesProvider, (_, _) {});
    await pumpEventQueue();
    expect(container.read(featureSwitchesProvider).off, {FeatureKeys.shop});

    off = {FeatureKeys.chat};
    container.read(activeGymIdProvider.notifier).set('g2');
    expect(container.read(featureSwitchesProvider).off, isEmpty);
    await pumpEventQueue();
    expect(container.read(featureSwitchesProvider).off, {FeatureKeys.chat});
  });

  testWidgets('with the shop off, no entry leads to it and links are refused', (
    tester,
  ) async {
    final container = apiContainer(
      policyAdapter(() => policy(off: {FeatureKeys.shop})),
    );
    await openAt(tester, container, AppRoutes.explore);
    expect(find.text('Challenges'), findsOneWidget);
    await tester.drag(find.byType(ListView).last, const Offset(0, -2000));
    await tester.pumpAndSettle();
    expect(find.text('Training partners'), findsOneWidget);
    expect(find.text('Club shop'), findsNothing);

    final router = container.read(routerProvider);
    for (final path in [
      AppRoutes.shop,
      AppRoutes.shopItem('s1'),
      '${AppRoutes.shopItem('s1')}/reserve',
    ]) {
      router.go(path);
      await tester.pumpAndSettle();
      expect(router.state.uri.path, AppRoutes.explore, reason: path);
    }

    router.go(AppRoutes.profile);
    await tester.pumpAndSettle();
    expect(find.text('My reservations'), findsNothing);
  });

  testWidgets('with the shop on, it opens', (tester) async {
    final container = apiContainer(policyAdapter(policy));
    await openAt(tester, container, AppRoutes.explore);
    final router = container.read(routerProvider)..go(AppRoutes.shop);
    await tester.pumpAndSettle();
    expect(router.state.uri.path, AppRoutes.shop);

    router.go(AppRoutes.profile);
    await tester.pumpAndSettle();
    expect(find.text('My reservations'), findsOneWidget);
  });

  testWidgets('with accounting off, My membership shows coming soon', (
    tester,
  ) async {
    final container = apiContainer(
      policyAdapter(() => policy(off: {FeatureKeys.accounting})),
    );
    await openAt(tester, container, AppRoutes.membership);
    expect(container.read(featureSwitchesProvider).off, {
      FeatureKeys.accounting,
    });
    expect(find.text('Coming soon'), findsOneWidget);
  });
}
