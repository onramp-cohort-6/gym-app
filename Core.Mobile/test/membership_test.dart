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

const _path = '/api/v1/me/membership';
const _member = {'userId': 'u1', 'displayName': 'Layla', 'avatarUrl': null};

Map<String, Object?> _plan({String status = 'Active'}) => {
  'id': 's1',
  'member': _member,
  'planId': 'p1',
  'planName': 'Yearly',
  'startsOn': '01032026',
  'expiresOn': '28022027',
  'status': status,
  'priceAtPurchase': 400.0,
  'discountAmount': 40.0,
  'renewedFromId': null,
  'frozenDays': 0,
};

Map<String, Object?> _due(String id, num amount, String on, String status) => {
  'id': id,
  'member': _member,
  'subscriptionId': 's1',
  'amount': amount,
  'dueOn': on,
  'status': status,
  'paymentId': null,
  'waivedReason': null,
};

/// The answer of the contract stub unless a part is replaced.
Map<String, Object?> _membership({
  Map<String, Object?>? plan,
  List<Object?> dues = const [],
  List<Object?>? receipts,
}) => {
  'currentSubscription': plan,
  'openDues': dues,
  'recentReceipts':
      receipts ??
      [
        {
          'paymentId': 'pay1',
          'receiptNumber': 'R-2026-0041',
          'paidAt': '01032026 08:15:00',
          'amount': 360.0,
        },
      ],
};

Future<(ProviderContainer, FakeHttpAdapter)> _open(
  WidgetTester tester,
  ResponseBody Function() answer, {
  String language = 'en',
  Size size = const Size(400, 1400),
  FeatureSwitches switches = const FeatureSwitches(),
}) async {
  tester.view.physicalSize = size;
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = FakeHttpAdapter(
    (request) => request.path == _path ? answer() : jsonBody(500, null),
  );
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
  container.read(routerProvider).go(AppRoutes.membership);
  await tester.pumpAndSettle();
  return (container, adapter);
}

int _reads(FakeHttpAdapter adapter) =>
    adapter.requests.where((request) => request.path == _path).length;

void main() {
  testWidgets('shows the plan, the end date, no dues and the receipts', (
    tester,
  ) async {
    await _open(tester, () => jsonBody(200, ok(_membership(plan: _plan()))));
    for (final text in [
      'Yearly',
      'Active',
      'Mar 1, 2026',
      'Feb 28, 2027',
      '0.00',
      'Nothing to pay right now.',
      'Receipt R-2026-0041',
      '360.00',
    ]) {
      expect(find.text(text), findsWidgets, reason: text);
    }
    // The value ends where the row ends.
    expect(
      tester.getTopRight(find.text('Feb 28, 2027')).dx,
      tester.getTopRight(find.text('360.00')).dx,
    );
    expect(find.textContaining('front desk'), findsOneWidget);
    // Read-only: nothing on the page pays or renews.
    expect(find.byType(AppButton), findsNothing);
  });

  testWidgets('adds up the open dues and marks an overdue one', (tester) async {
    await _open(
      tester,
      () => jsonBody(
        200,
        ok(
          _membership(
            plan: _plan(),
            dues: [
              _due('d1', 1200.5, '01122026', 'Overdue'),
              _due('d2', 40, '01012027', 'Open'),
            ],
          ),
        ),
      ),
    );
    expect(find.text('1,240.50'), findsOneWidget);
    expect(find.text('Due Dec 1, 2026'), findsOneWidget);
    expect(find.text('Due Jan 1, 2027'), findsOneWidget);
    expect(find.text('Overdue'), findsOneWidget);
    expect(find.text('Nothing to pay right now.'), findsNothing);
  });

  for (final (status, label) in [
    ('Frozen', 'Frozen'),
    ('Expired', 'Expired'),
    ('Cancelled', 'Cancelled'),
  ]) {
    testWidgets('shows a $status plan', (tester) async {
      await _open(
        tester,
        () => jsonBody(200, ok(_membership(plan: _plan(status: status)))),
      );
      expect(find.text(label), findsOneWidget);
    });
  }

  testWidgets('a status the app does not know shows the plan without a badge', (
    tester,
  ) async {
    await _open(
      tester,
      () => jsonBody(200, ok(_membership(plan: _plan(status: 'Paused')))),
    );
    expect(find.text('Yearly'), findsOneWidget);
    expect(find.byType(AppStatusBadge), findsNothing);
  });

  testWidgets('a member without a plan or receipts sees both notes', (
    tester,
  ) async {
    await _open(
      tester,
      () => jsonBody(200, ok(_membership(receipts: const []))),
    );
    expect(find.text('You have no current plan in this gym.'), findsOneWidget);
    expect(find.text('No receipts yet.'), findsOneWidget);
  });

  testWidgets('switched off: coming soon and no request', (tester) async {
    final (_, adapter) = await _open(
      tester,
      () => jsonBody(200, ok(_membership(plan: _plan()))),
      switches: const FeatureSwitches(off: {FeatureKeys.accounting}),
    );
    expect(find.text('Coming soon'), findsOneWidget);
    expect(_reads(adapter), 0);
  });

  testWidgets('an error offers a retry that reads again', (tester) async {
    var fail = true;
    await _open(
      tester,
      () => fail
          ? jsonBody(500, null)
          : jsonBody(200, ok(_membership(plan: _plan()))),
    );
    expect(find.text('Yearly'), findsNothing);
    fail = false;
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();
    expect(find.text('Yearly'), findsOneWidget);
  });

  testWidgets('a refused member sees no retry', (tester) async {
    await _open(tester, () => emptyBody(403));
    expect(find.text('Try again'), findsNothing);
    expect(find.text('Yearly'), findsNothing);
  });

  testWidgets('a gym switch reads the membership of the new gym', (
    tester,
  ) async {
    final (container, adapter) = await _open(
      tester,
      () => jsonBody(200, ok(_membership(plan: _plan()))),
    );
    expect(_reads(adapter), 1);
    container.read(activeGymIdProvider.notifier).set('g2');
    await tester.pumpAndSettle();
    expect(_reads(adapter), 2);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('large text fits a small phone ($language)', (tester) async {
      tester.platformDispatcher.textScaleFactorTestValue = 2;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await _open(
        tester,
        () => jsonBody(
          200,
          ok(
            _membership(
              plan: _plan(),
              dues: [_due('d1', 1200.5, '01122026', 'Overdue')],
            ),
          ),
        ),
        language: language,
        size: const Size(320, 568),
      );
      await tester.drag(find.byType(ListView).last, const Offset(0, -900));
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
    });
  }
}
