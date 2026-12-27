import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/chats/chats_providers.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

Map<String, Object?> _row(
  String id,
  String type, {
  String? name,
  String? partner,
  int unread = 0,
  bool muted = false,
}) => {
  'id': id,
  'type': type,
  'name': name,
  'partner': partner == null
      ? null
      : {'userId': 'u-$id', 'displayName': partner, 'avatarUrl': null},
  'lastMessage': {
    'senderName': 'Someone',
    'bodyPreview': 'See you at six',
    'status': 'Sent',
    'sentAt': '21122026 09:00:00',
  },
  'unreadCount': unread,
  'isMuted': muted,
  'isReadOnly': false,
  'lastActivityAt': '21122026 09:00:00',
};

/// The Chats tab over a fake network.
Future<(FakeHttpAdapter, ProviderContainer)> _open(
  WidgetTester tester, {
  String locale = 'en',
  FeatureSwitches switches = const FeatureSwitches(),
  bool failList = false,
}) async {
  final adapter = FakeHttpAdapter((r) {
    if (r.path == '/api/v1/conversations/unread-count') {
      return jsonBody(200, ok({'total': 7}));
    }
    if (r.path == '/api/v1/conversations') {
      if (failList) return emptyBody(500);
      final second = r.queryParameters['cursor'] != null;
      return jsonBody(
        200,
        ok({
          'items': second
              ? [_row('d2', 'Direct', partner: 'Nadia Khoury', muted: true)]
              : [
                  _row('g', 'General', name: 'General', unread: 2),
                  _row('d1', 'Direct', partner: 'Marcus Vance', unread: 5),
                ],
          'nextCursor': second ? null : 'next',
        }),
      );
    }
    return jsonBody(200, ok(null));
  });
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
  container.read(routerProvider).go(AppRoutes.chats);
  await tester.pumpAndSettle();
  return (adapter, container);
}

void main() {
  testWidgets('lists every page, and the badge is the server count', (
    tester,
  ) async {
    final (adapter, container) = await _open(tester);
    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.text('Nadia Khoury'), findsOneWidget);
    expect(container.read(totalUnreadProvider), 7);
    expect(
      adapter.requests.map((r) => r.path),
      contains('/api/v1/conversations/unread-count'),
    );
  });

  testWidgets('a failed list shows Try again and asks the badge nothing', (
    tester,
  ) async {
    final (adapter, container) = await _open(tester, failList: true);
    expect(find.text('Try again'), findsOneWidget);
    expect(container.read(totalUnreadProvider), 0);
    expect(
      adapter.requests.map((r) => r.path),
      isNot(contains('/api/v1/conversations/unread-count')),
    );
  });

  testWidgets('with chat off nothing is asked', (tester) async {
    final (adapter, container) = await _open(
      tester,
      switches: const FeatureSwitches(off: {FeatureKeys.chat}),
    );
    expect(container.read(totalUnreadProvider), 0);
    expect(
      adapter.requests.where((r) => r.path.contains('/conversations')),
      isEmpty,
    );
  });

  testWidgets('opening a chat marks it read on the server', (tester) async {
    final (adapter, _) = await _open(tester);
    await tester.tap(find.text('Marcus Vance'));
    await tester.pumpAndSettle();
    expect(
      adapter.requests.map((r) => '${r.method} ${r.path}'),
      contains('PUT /api/v1/conversations/d1/read'),
    );
  });

  testWidgets('the Arabic list is right-to-left and does not overflow', (
    tester,
  ) async {
    await _open(tester, locale: 'ar');
    expect(
      Directionality.of(tester.element(find.text('Marcus Vance'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
