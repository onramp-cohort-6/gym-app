import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/assistant_api.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';

Map<String, Object?> _answer() => {
  'id': 'a-1',
  'role': 'Assistant',
  'content': 'The gym opens at 6.',
  'createdAt': '21122026 08:00:05',
  'citations': [
    {
      'rank': 1,
      'documentId': 'd-1',
      'title': 'Opening hours',
      'sourceType': 'Policy',
      'snippet': 'Open 06:00 to 23:00.',
    },
  ],
  'canEscalate': false,
};

Object? _payload(String method, String path) {
  if (method == 'POST' && path == '/api/v1/assistant/conversations') {
    return {'id': 'conv-1', 'title': 'New chat', 'status': 'Open'};
  }
  if (path.endsWith('/messages') && method == 'POST') {
    return {'userMessageId': 'q-1', 'assistantMessage': _answer()};
  }
  if (path.endsWith('/messages')) {
    return {
      'items': [_answer()],
      'nextCursor': null,
    };
  }
  if (path.endsWith('/escalations')) {
    return {
      'id': 'e-1',
      'status': 'Open',
      'reason': 'UserAsked',
      'createdAt': '21122026 08:01:00',
    };
  }
  return {
    'id': 'conv-1',
    'title': 'Opening hours',
    'status': 'Escalated',
    'escalation': {
      'id': 'e-1',
      'status': 'Answered',
      'question': 'When do you open?',
      'createdAt': '21122026 08:01:00',
      'answeredAt': '21122026 09:00:00',
    },
  };
}

void main() {
  test('asking without a conversation starts one first', () async {
    final adapter = okAdapter(_payload);
    final api = apiContainer(adapter).read(assistantApiProvider);

    final (:conversationId, :reply) = await api.ask(
      conversationId: null,
      question: 'When do you open?',
    );

    final [create, send] = adapter.requests;
    expect(create.path, '/api/v1/assistant/conversations');
    expect(send.path, '/api/v1/assistant/conversations/conv-1/messages');
    expect(jsonDecode(send.data as String), {'content': 'When do you open?'});
    expect(conversationId, 'conv-1');
    expect(reply.userMessageId, 'q-1');
    expect(reply.assistantMessage.role, AssistantRole.assistant);
    expect(
      reply.assistantMessage.citations.single.sourceType,
      KnowledgeSourceType.policy,
    );
  });

  test('asking in a conversation sends only the question', () async {
    final adapter = okAdapter(_payload);

    await apiContainer(adapter)
        .read(assistantApiProvider)
        .ask(conversationId: 'conv-1', question: 'Hi');

    expect(
      adapter.requests.single.path,
      '/api/v1/assistant/conversations/conv-1/messages',
    );
  });

  test('a conversation carries its escalation summary', () async {
    final adapter = okAdapter(_payload);
    final api = apiContainer(adapter).read(assistantApiProvider);

    final conversation = await api.conversation('conv-1');
    final page = await api.messages('conv-1');

    expect(conversation.status, AssistantConversationStatus.escalated);
    final escalation = conversation.escalation!;
    expect(escalation.status, EscalationStatus.answered);
    expect(escalation.answeredAtUtc, DateTime.utc(2026, 12, 21, 9));
    expect(page.items.single.createdAtUtc, DateTime.utc(2026, 12, 21, 8, 0, 5));
  });

  test('escalate sends the question id', () async {
    final adapter = okAdapter(_payload);

    final created = await apiContainer(adapter)
        .read(assistantApiProvider)
        .escalate('conv-1', messageId: 'q-1');

    final request = adapter.requests.single;
    expect(request.path, '/api/v1/assistant/conversations/conv-1/escalations');
    expect(jsonDecode(request.data as String), {'messageId': 'q-1'});
    expect(created.reason, EscalationReason.userAsked);
    expect(created.createdAtUtc, DateTime.utc(2026, 12, 21, 8, 1));
  });

  test('a second escalation is the API conflict', () async {
    final adapter = FakeHttpAdapter(
      (_) => jsonBody(409, {
        'status': false,
        'message': 'An escalation is already open.',
        'code': 'Escalation.AlreadyOpen',
        'errors': null,
        'payload': null,
      }),
    );

    expect(
      apiContainer(adapter)
          .read(assistantApiProvider)
          .escalate('conv-1', messageId: 'q-1'),
      throwsA(
        isA<ApiException>().having(
          (e) => e.code,
          'code',
          'Escalation.AlreadyOpen',
        ),
      ),
    );
  });
}
