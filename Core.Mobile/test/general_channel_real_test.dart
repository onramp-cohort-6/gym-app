import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/realtime_api.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';
import 'support/fake_hub.dart';

Map<String, Object?> _message(
  String id,
  String body, {
  String sender = 'u2',
  String status = 'Sent',
  String sentAt = '20122026 08:00:00',
}) => {
  'id': id,
  'senderUserId': sender,
  'senderName': sender == 'me' ? 'Layla' : 'Nadia Khoury',
  'senderAvatarUrl': null,
  'body': body,
  'status': status,
  'sentAt': sentAt,
  'replyToStory': null,
};

/// The channel's routes. [messages] is newest first, like the API.
class _Server {
  List<Object?> messages = [
    _message('m2', 'Doors open at six', sentAt: '20122026 09:00:00'),
    _message('m1', 'Count me in', sender: 'me'),
  ];
  String? nextCursor;
  List<Object?> older = [
    _message('m0', 'Welcome to the gym', sentAt: '19122026 09:00:00'),
  ];
  bool failSend = false;
  bool failProfile = false;

  ResponseBody call(RequestOptions r) {
    final p = r.path;
    if (p == '/api/v1/me/profile') {
      if (failProfile) return emptyBody(500);
      return jsonBody(
        200,
        ok({
          'userId': 'me',
          'firstName': 'Layla',
          'lastName': 'Haddad',
          'displayName': 'Layla H.',
          'avatarUrl': null,
          'username': null,
          'memberNumber': null,
          'bio': null,
          'goals': null,
          'experienceLevel': null,
          'preferredTimes': <Object>[],
          'dateOfBirth': null,
          'gender': null,
          'levelName': 'Level 1',
          'lookingForPartner': false,
          'showOnLeaderboard': true,
          'pushEnabled': true,
          'inAppEnabled': true,
        }),
      );
    }
    if (p == '/api/v1/conversations') {
      return jsonBody(
        200,
        ok({
          'items': [
            {
              'id': 'c1',
              'type': 'General',
              'name': 'General',
              'partner': null,
              'lastMessage': null,
              'unreadCount': 0,
              'isMuted': false,
              'isReadOnly': false,
              'lastActivityAt': '21122026 09:00:00',
            },
          ],
          'nextCursor': null,
        }),
      );
    }
    if (p.endsWith('/messages') && r.method == 'GET') {
      final isOlder = r.queryParameters['cursor'] != null;
      return jsonBody(
        200,
        ok({
          'items': isOlder ? older : messages,
          'nextCursor': isOlder ? null : nextCursor,
        }),
      );
    }
    if (p.endsWith('/messages') && r.method == 'POST') {
      return failSend
          ? jsonBody(409, {'status': false, 'code': 'Conversation.ReadOnly'})
          : jsonBody(200, ok(_message('m9', 'Hello all', sender: 'me')));
    }
    if (p.endsWith('/read')) {
      return jsonBody(200, ok({'lastReadAt': '21122026 10:00:00'}));
    }
    if (r.method == 'GET') {
      return jsonBody(
        200,
        ok({
          'id': 'c1',
          'type': 'General',
          'name': 'General',
          'partner': null,
          'isReadOnly': false,
          'isMuted': false,
          'partnerLastReadAt': null,
        }),
      );
    }
    return jsonBody(200, ok(null));
  }
}

Future<(FakeHttpAdapter, FakeHub)> _open(
  WidgetTester tester,
  _Server server, {
  String locale = 'en',
}) async {
  tester.view.physicalSize = const Size(400, 1400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = FakeHttpAdapter(server.call);
  final hub = FakeHub();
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
      openHubProvider.overrideWithValue(hub.open),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(locale));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.generalChannel);
  await tester.pumpAndSettle();
  return (adapter, hub);
}

Iterable<String> _calls(FakeHttpAdapter a, String method) =>
    a.requests.where((r) => r.method == method).map((r) => r.path);

/// The General channel over a fake network.
void main() {
  testWidgets('reads the channel by its id, shows who is who and marks read', (
    tester,
  ) async {
    final (adapter, _) = await _open(tester, _Server());
    expect(find.text('Doors open at six'), findsOneWidget);
    expect(find.text('Count me in'), findsOneWidget);
    expect(find.text('You'), findsOneWidget);
    expect(_calls(adapter, 'PUT'), contains('/api/v1/conversations/c1/read'));
  });

  testWidgets('older messages load on request', (tester) async {
    final server = _Server()..nextCursor = 'next';
    await _open(tester, server);
    await tester.tap(find.text('Load earlier messages'));
    await tester.pumpAndSettle();
    expect(find.text('Welcome to the gym'), findsOneWidget);
    expect(find.text('Load earlier messages'), findsNothing);
  });

  testWidgets('a sent message is posted and shown', (tester) async {
    final (adapter, _) = await _open(tester, _Server());
    await tester.enterText(find.byType(TextField), 'Hello all');
    await tester.tap(find.byTooltip('Send'));
    await tester.pumpAndSettle();
    expect(find.text('Hello all'), findsOneWidget);
    expect(
      _calls(adapter, 'POST'),
      contains('/api/v1/conversations/c1/messages'),
    );
  });

  testWidgets('a refused send keeps the text and shows the error', (
    tester,
  ) async {
    await _open(tester, _Server()..failSend = true);
    await tester.enterText(find.byType(TextField), 'Hello all');
    await tester.tap(find.byTooltip('Send'));
    await tester.pumpAndSettle();
    expect(find.text('Your message was not sent. Try again.'), findsOneWidget);
    expect(
      tester.widget<TextField>(find.byType(TextField)).controller!.text,
      'Hello all',
    );
  });

  testWidgets('delete and mute use the conversation routes', (tester) async {
    final (adapter, _) = await _open(tester, _Server());
    await tester.tap(find.byTooltip('Delete message'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Delete'));
    await tester.pumpAndSettle();
    expect(find.text('This message was deleted.'), findsOneWidget);
    expect(
      _calls(adapter, 'DELETE'),
      contains('/api/v1/conversations/c1/messages/m1'),
    );

    await tester.tap(find.byTooltip('Mute channel'));
    await tester.pumpAndSettle();
    expect(find.byTooltip('Unmute channel'), findsOneWidget);
    expect(_calls(adapter, 'PUT'), contains('/api/v1/conversations/c1/mute'));
  });

  testWidgets('a live event brings the new message', (tester) async {
    final server = _Server();
    final (_, hub) = await _open(tester, server);
    server.messages = [
      _message('m3', 'Class moved to seven', sentAt: '21122026 09:00:00'),
      ...server.messages,
    ];
    hub.send(RealtimeEventType.messageCreated, {'conversationId': 'c1'});
    await tester.pumpAndSettle();
    expect(find.text('Class moved to seven'), findsOneWidget);
    expect(find.text('Doors open at six'), findsOneWidget);
  });

  testWidgets('an event of another conversation changes nothing', (
    tester,
  ) async {
    final (adapter, hub) = await _open(tester, _Server());
    final before = adapter.requests.length;
    hub.send(RealtimeEventType.messageCreated, {'conversationId': 'other'});
    await tester.pumpAndSettle();
    expect(
      adapter.requests.skip(before).where((r) => r.path.endsWith('/messages')),
      isEmpty,
    );
  });

  testWidgets('a message is not marked read while another tab is open', (
    tester,
  ) async {
    final server = _Server();
    final (adapter, hub) = await _open(tester, server);
    final container = ProviderScope.containerOf(
      tester.element(find.byType(GymhiveApp)),
    );
    container.read(routerProvider).go(AppRoutes.profile);
    await tester.pumpAndSettle();
    adapter.requests.clear();
    server.messages = [
      _message('m3', 'Class moved to seven', sentAt: '21122026 09:00:00'),
      ...server.messages,
    ];
    hub.send(RealtimeEventType.messageCreated, {'conversationId': 'c1'});
    await tester.pumpAndSettle();
    expect(
      _calls(adapter, 'PUT'),
      isNot(contains('/api/v1/conversations/c1/read')),
    );

    container.read(routerProvider).go(AppRoutes.generalChannel);
    await tester.pumpAndSettle();
    expect(_calls(adapter, 'PUT'), contains('/api/v1/conversations/c1/read'));
  });

  testWidgets('an older message hidden by staff loses its text', (
    tester,
  ) async {
    final server = _Server()..nextCursor = 'next';
    final (_, hub) = await _open(tester, server);
    await tester.tap(find.text('Load earlier messages'));
    await tester.pumpAndSettle();
    hub.send(RealtimeEventType.messageDeleted, {
      'conversationId': 'c1',
      'messageId': 'm0',
      'status': 'Hidden',
    });
    await tester.pumpAndSettle();
    expect(find.text('Welcome to the gym'), findsNothing);
    expect(find.text('This message was deleted.'), findsOneWidget);
  });

  testWidgets('a failed load offers Try again at once', (tester) async {
    await _open(tester, _Server()..failProfile = true);
    expect(find.text('Try again'), findsOneWidget);
  });

  testWidgets('the Arabic channel is right-to-left and does not overflow', (
    tester,
  ) async {
    await _open(tester, _Server(), locale: 'ar');
    expect(
      Directionality.of(tester.element(find.text('Doors open at six'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
