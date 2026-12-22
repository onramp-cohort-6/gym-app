import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/chat_api.dart';

import 'support/api_container.dart';

Map<String, Object?> _message({String status = 'Sent'}) => {
  'id': 'm-1',
  'senderUserId': 'u-2',
  'senderName': 'Omar',
  'senderAvatarUrl': null,
  'body': 'See you at 6?',
  'status': status,
  'sentAt': '21122026 17:30:00',
  'replyToStory': null,
};

void main() {
  test('conversations come back as a cursor page', () async {
    final adapter = okAdapter(
      (_, _) => {
        'items': [
          {
            'id': 'c-1',
            'type': 'Direct',
            'name': null,
            'partner': {
              'userId': 'u-2',
              'displayName': 'Omar',
              'avatarUrl': null,
            },
            'lastMessage': {
              'senderName': 'Omar',
              'bodyPreview': 'See you at 6?',
              'sentAt': '21122026 17:30:00',
              'status': 'Sent',
            },
            'unreadCount': 2,
            'isMuted': false,
            'isReadOnly': false,
            'lastActivityAt': '21122026 17:30:00',
          },
        ],
        'nextCursor': 'next',
      },
    );

    final page = await apiContainer(adapter)
        .read(chatApiProvider)
        .conversations(type: ConversationType.direct);

    expect(adapter.requests.single.path, '/api/v1/conversations');
    expect(adapter.requests.single.queryParameters['type'], 'Direct');
    final row = page.items.single;
    expect(row.partner?.displayName, 'Omar');
    expect(row.lastMessage?.sentAtUtc, DateTime.utc(2026, 12, 21, 17, 30));
    expect(row.lastActivityAtUtc, DateTime.utc(2026, 12, 21, 17, 30));
    expect(page.hasMore, isTrue);
  });

  test('a channel loads its header and messages', () async {
    final adapter = okAdapter(
      (_, path) => path.endsWith('/messages')
          ? {
              'items': [_message(status: 'Deleted')],
              'nextCursor': null,
            }
          : {
              'id': 'c-1',
              'type': 'General',
              'name': 'General',
              'partner': null,
              'isReadOnly': false,
              'isMuted': true,
              'partnerLastReadAt': null,
            },
    );
    final api = apiContainer(adapter).read(chatApiProvider);

    final header = await api.conversation('c-1');
    final page = await api.messages('c-1', cursor: 'abc', take: 30);

    expect(header.type, ConversationType.general);
    expect(header.partnerLastReadAtUtc, isNull);
    expect(adapter.requests.last.path, '/api/v1/conversations/c-1/messages');
    expect(adapter.requests.last.queryParameters, {
      'cursor': 'abc',
      'take': 30,
    });
    expect(page.items.single.status, MessageStatus.deleted);
    expect(page.hasMore, isFalse);
  });

  test('send posts the body and reads the message', () async {
    final adapter = okAdapter((_, _) => _message());

    final sent = await apiContainer(adapter)
        .read(chatApiProvider)
        .send('c-1', 'See you at 6?');

    final request = adapter.requests.single;
    expect(request.method, 'POST');
    expect(request.path, '/api/v1/conversations/c-1/messages');
    expect(jsonDecode(request.data as String), {
      'body': 'See you at 6?',
      'replyToStoryId': null,
    });
    expect(sent.sentAtUtc, DateTime.utc(2026, 12, 21, 17, 30));
  });

  test('delete, read and mute hit their routes', () async {
    final adapter = okAdapter(
      (_, path) =>
          path.endsWith('/read') ? {'lastReadAt': '21122026 18:00:00'} : null,
    );
    final api = apiContainer(adapter).read(chatApiProvider);

    await api.deleteMessage('c-1', 'm-1');
    final readAt = await api.markRead('c-1');
    await api.setMuted('c-1', muted: true);
    await api.setMuted('c-1', muted: false);

    expect(adapter.requests.map((r) => '${r.method} ${r.path}'), [
      'DELETE /api/v1/conversations/c-1/messages/m-1',
      'PUT /api/v1/conversations/c-1/read',
      'PUT /api/v1/conversations/c-1/mute',
      'DELETE /api/v1/conversations/c-1/mute',
    ]);
    expect(readAt, DateTime.utc(2026, 12, 21, 18));
  });
}
