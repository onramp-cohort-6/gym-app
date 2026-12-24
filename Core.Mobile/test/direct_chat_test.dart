import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/realtime_api.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';
import 'support/fake_hub.dart';

Map<String, Object?> _header({
  bool readOnly = false,
  String? partnerReadAt,
}) => {
  'id': 'c1',
  'type': 'Direct',
  'name': null,
  'partner': {'userId': 'u1', 'displayName': 'Marcus Vance', 'avatarUrl': null},
  'isReadOnly': readOnly,
  'isMuted': false,
  'partnerLastReadAt': partnerReadAt,
};

Map<String, Object?> _message(
  String id,
  String body, {
  bool mine = false,
  String status = 'Sent',
  String sentAt = '20122026 08:00:00',
}) => {
  'id': id,
  'senderUserId': mine ? 'me' : 'u1',
  'senderName': mine ? 'Layla' : 'Marcus Vance',
  'senderAvatarUrl': null,
  'body': body,
  'status': status,
  'sentAt': sentAt,
  'replyToStory': null,
};

/// The chat's routes. [messages] is newest first, like the API.
class _Server {
  _Server({
    this.messages = const [],
    this.readOnly = false,
    this.partnerReadAt,
    this.older,
  });

  List<Object?> messages;
  bool readOnly;
  String? partnerReadAt;
  List<Object?>? older;
  ResponseBody Function()? onSend;

  ResponseBody call(RequestOptions r) {
    if (r.path.endsWith('/messages') && r.method == 'GET') {
      final isOlder = r.queryParameters['cursor'] != null;
      return jsonBody(
        200,
        ok({
          'items': isOlder ? older : messages,
          'nextCursor': !isOlder && older != null ? 'next' : null,
        }),
      );
    }
    if (r.method == 'GET') {
      return jsonBody(
        200,
        ok(_header(readOnly: readOnly, partnerReadAt: partnerReadAt)),
      );
    }
    if (r.method == 'POST') return onSend!();
    if (r.path.endsWith('/read')) {
      return jsonBody(200, ok({'lastReadAt': '21122026 10:00:00'}));
    }
    return jsonBody(200, ok(null));
  }
}

Future<FakeHttpAdapter> _open(
  WidgetTester tester,
  _Server server, {
  ResponseBody Function(RequestOptions)? respond,
  String locale = 'en',
  FeatureSwitches switches = const FeatureSwitches(),
  FakeHub? hub,
}) async {
  tester.view.physicalSize = const Size(400, 1400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = FakeHttpAdapter(respond ?? server.call);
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
      if (hub != null) openHubProvider.overrideWithValue(hub.open),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(locale));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.directChat('c1'));
  await tester.pumpAndSettle();
  return adapter;
}

Iterable<String> _calls(FakeHttpAdapter adapter, String method) =>
    adapter.requests.where((r) => r.method == method).map((r) => r.path);

void main() {
  testWidgets('shows the partner, the messages in order and marks read', (
    tester,
  ) async {
    final adapter = await _open(
      tester,
      _Server(
        messages: [
          _message('m2', 'See you there', sentAt: '20122026 09:00:00'),
          _message('m1', 'Six tonight?', mine: true),
        ],
      ),
    );

    expect(find.text('MARCUS VANCE'), findsOneWidget);
    expect(
      tester.getTopLeft(find.text('Six tonight?')).dy,
      lessThan(tester.getTopLeft(find.text('See you there')).dy),
    );
    expect(_calls(adapter, 'PUT'), ['/api/v1/conversations/c1/read']);
  });

  testWidgets('the header says who this is and opens the profile', (
    tester,
  ) async {
    await _open(tester, _Server());

    await tester.tap(find.text('Training Partner · View Profile'));
    await tester.pumpAndSettle();

    expect(find.text('MEMBER'), findsOneWidget);
  });

  testWidgets('each day is named once above its messages', (tester) async {
    await _open(
      tester,
      _Server(
        messages: [
          _message('m3', 'Three', sentAt: '21112026 09:00:00'),
          _message('m2', 'Two', sentAt: '20112026 09:00:00'),
          _message('m1', 'One', sentAt: '20112026 08:00:00'),
        ],
      ),
    );

    expect(find.text('Fri, Nov 20'), findsOneWidget);
    expect(find.text('Sat, Nov 21'), findsOneWidget);
    expect(
      tester.getTopLeft(find.text('Fri, Nov 20')).dy,
      lessThan(tester.getTopLeft(find.text('One')).dy),
    );
  });

  testWidgets('a story reply says so', (tester) async {
    await _open(
      tester,
      _Server(
        messages: [
          {
            ..._message('m1', 'Nice pacing!', mine: true),
            'replyToStory': {
              'storyId': 's1',
              'thumbnailUrl': null,
              'isExpired': true,
            },
          },
        ],
      ),
    );

    expect(find.text("Replied to Marcus Vance's story"), findsOneWidget);
  });

  testWidgets('sends a message and shows it', (tester) async {
    final server = _Server()
      ..onSend = () => jsonBody(200, ok(_message('m9', 'Hello', mine: true)));
    final adapter = await _open(tester, server);

    await tester.enterText(find.byType(TextFormField), 'Hello');
    await tester.tap(find.byTooltip('Send'));
    await tester.pumpAndSettle();

    expect(_calls(adapter, 'POST'), ['/api/v1/conversations/c1/messages']);
    expect(find.text('Hello'), findsOneWidget);
  });

  testWidgets('a chat that just became read-only shows the banner', (
    tester,
  ) async {
    final server = _Server();
    server.onSend = () {
      server.readOnly = true;
      return jsonBody(409, {'status': false, 'code': 'Conversation.ReadOnly'});
    };
    await _open(tester, server);

    await tester.enterText(find.byType(TextFormField), 'Hello');
    await tester.tap(find.byTooltip('Send'));
    await tester.pumpAndSettle();

    expect(find.textContaining('read-only'), findsOneWidget);
    expect(find.byType(TextFormField), findsNothing);
  });

  testWidgets('an ended partnership is read-only', (tester) async {
    await _open(
      tester,
      _Server(readOnly: true, messages: [_message('m1', 'Old words')]),
    );

    expect(find.text('Old words'), findsOneWidget);
    expect(find.textContaining('read-only'), findsOneWidget);
    expect(find.byType(TextFormField), findsNothing);
  });

  testWidgets('a deleted message shows as deleted', (tester) async {
    await _open(
      tester,
      _Server(messages: [_message('m1', '', status: 'Deleted')]),
    );

    expect(find.text('This message was deleted.'), findsOneWidget);
  });

  testWidgets('deleting my message asks first', (tester) async {
    final adapter = await _open(
      tester,
      _Server(messages: [_message('m1', 'Oops', mine: true)]),
    );

    await tester.tap(find.byTooltip('Delete message'));
    await tester.pumpAndSettle();
    expect(_calls(adapter, 'DELETE'), isEmpty);
    await tester.tap(find.text('Delete'));
    await tester.pumpAndSettle();

    expect(_calls(adapter, 'DELETE'), ['/api/v1/conversations/c1/messages/m1']);
    expect(find.text('Oops'), findsNothing);
    expect(find.text('This message was deleted.'), findsOneWidget);
  });

  testWidgets('Seen shows once under my newest message the partner read', (
    tester,
  ) async {
    await _open(
      tester,
      _Server(
        partnerReadAt: '20122026 09:30:00',
        messages: [
          _message('m3', 'Later', mine: true, sentAt: '20122026 10:00:00'),
          _message('m2', 'Read two', mine: true, sentAt: '20122026 09:00:00'),
          _message('m1', 'Read one', mine: true),
        ],
      ),
    );

    expect(find.text('Seen'), findsOneWidget);
    expect(
      tester.getTopLeft(find.text('Seen')).dy,
      allOf(
        greaterThan(tester.getTopLeft(find.text('Read two')).dy),
        lessThan(tester.getTopLeft(find.text('Later')).dy),
      ),
    );
  });

  testWidgets('mutes the chat', (tester) async {
    final adapter = await _open(tester, _Server());

    await tester.tap(find.byTooltip('Mute chat'));
    await tester.pumpAndSettle();

    expect(_calls(adapter, 'PUT'), contains('/api/v1/conversations/c1/mute'));
    expect(find.byTooltip('Unmute chat'), findsOneWidget);
  });

  testWidgets('pulling down reads the chat again', (tester) async {
    final server = _Server(messages: [_message('m1', 'First')]);
    await _open(tester, server);
    server.messages = [
      _message('m2', 'Second', sentAt: '20122026 09:00:00'),
      _message('m1', 'First'),
    ];

    await tester.fling(find.text('First'), const Offset(0, 900), 1000);
    await tester.pumpAndSettle();

    expect(find.text('Second'), findsOneWidget);
  });

  group('live', () {
    final first = _message('m1', 'First');
    final second = _message('m2', 'Second', sentAt: '20122026 09:00:00');

    /// Disconnects, so no timer outlives the test.
    Future<void> leave(WidgetTester tester) =>
        tester.pumpWidget(const SizedBox());

    int reads(FakeHttpAdapter adapter) => _calls(
      adapter,
      'GET',
    ).where((path) => path.endsWith('/c1/messages')).length;

    testWidgets('a new message appears and is marked read', (tester) async {
      final server = _Server(messages: [first]);
      final hub = FakeHub();
      final adapter = await _open(tester, server, hub: hub);
      server.messages = [second, first];
      hub.send(RealtimeEventType.messageCreated, {'conversationId': 'c1'});
      await tester.pumpAndSettle();

      expect(find.text('First'), findsOneWidget);
      expect(find.text('Second'), findsOneWidget);
      expect(_calls(adapter, 'PUT'), hasLength(2));
      hub.drop();
      await leave(tester);
    });

    testWidgets('an event of another chat reads nothing', (tester) async {
      final hub = FakeHub();
      final adapter = await _open(tester, _Server(messages: [first]), hub: hub);
      hub.send(RealtimeEventType.messageCreated, {'conversationId': 'c2'});
      await tester.pumpAndSettle();

      expect(reads(adapter), 1);
    });

    testWidgets('without a connection the chat is read every 30 seconds', (
      tester,
    ) async {
      final server = _Server(messages: [first]);
      final hub = FakeHub()..isDown = true;
      await _open(tester, server, hub: hub);
      server.messages = [second, first];
      await tester.pump(const Duration(seconds: 31));
      await tester.pumpAndSettle();

      expect(find.text('Second'), findsOneWidget);
    });

    testWidgets('earlier messages stay, and a deleted one is updated', (
      tester,
    ) async {
      final server = _Server(messages: [second], older: [first]);
      final hub = FakeHub();
      await _open(tester, server, hub: hub);
      await tester.tap(find.text('Load earlier messages'));
      await tester.pumpAndSettle();
      server.messages = [
        _message('m2', '', status: 'Deleted', sentAt: '20122026 09:00:00'),
      ];
      hub.send(RealtimeEventType.messageDeleted, {'conversationId': 'c1'});
      await tester.pumpAndSettle();

      expect(find.text('First'), findsOneWidget);
      expect(find.text('Second'), findsNothing);
      expect(find.text('This message was deleted.'), findsOneWidget);
      expect(find.text('Load earlier messages'), findsNothing);
    });

    testWidgets('more than a page missed leaves no hole', (tester) async {
      final server = _Server(messages: [first]);
      final hub = FakeHub();
      await _open(tester, server, hub: hub);
      server
        ..messages = [_message('m9', 'Newest', sentAt: '21122026 09:00:00')]
        ..older = [second, first];
      hub.send(RealtimeEventType.messageCreated, {'conversationId': 'c1'});
      await tester.pumpAndSettle();

      expect(find.text('Newest'), findsOneWidget);
      expect(find.text('First'), findsNothing);
      expect(find.text('Load earlier messages'), findsOneWidget);
    });

    testWidgets('my own message is not shown twice', (tester) async {
      final mine = _message(
        'm9',
        'Hello',
        mine: true,
        sentAt: '20122026 09:00:00',
      );
      final server = _Server(messages: [first]);
      final hub = FakeHub();
      server.onSend = () {
        server.messages = [mine, first];
        hub.send(RealtimeEventType.messageCreated, {'conversationId': 'c1'});
        return jsonBody(200, ok(mine));
      };
      await _open(tester, server, hub: hub);
      await tester.enterText(find.byType(TextFormField), 'Hello');
      await tester.tap(find.byTooltip('Send'));
      await tester.pumpAndSettle();

      expect(find.text('Hello'), findsOneWidget);
    });
  });

  testWidgets('loads earlier messages', (tester) async {
    await _open(
      tester,
      _Server(
        messages: [_message('m2', 'Newer', sentAt: '20122026 09:00:00')],
        older: [_message('m1', 'Older')],
      ),
    );

    await tester.tap(find.text('Load earlier messages'));
    await tester.pumpAndSettle();

    expect(find.text('Older'), findsOneWidget);
    expect(find.text('Newer'), findsOneWidget);
    expect(find.text('Load earlier messages'), findsNothing);
  });

  testWidgets('a chat that does not exist says so', (tester) async {
    await _open(
      tester,
      _Server(),
      respond: (_) =>
          jsonBody(404, {'status': false, 'code': 'Conversation.NotFound'}),
    );

    expect(find.text('Chat not found'), findsOneWidget);
  });

  testWidgets('with chat off no request is made', (tester) async {
    final adapter = await _open(
      tester,
      _Server(),
      switches: const FeatureSwitches(off: {FeatureKeys.chat}),
    );

    expect(adapter.requestsAfterHome, isEmpty);
    expect(find.text('Coming soon'), findsOneWidget);
  });

  testWidgets('works in Arabic', (tester) async {
    await _open(
      tester,
      _Server(messages: [_message('m1', 'مرحبا')]),
      locale: 'ar',
    );

    expect(find.text('مرحبا'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
}
