import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/features/assistant/assistant_models.dart';
import 'package:gymhive/features/assistant/assistant_providers.dart';
import 'package:gymhive/features/assistant/assistant_repository.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';

Map<String, Object?> _message(
  String id,
  String role,
  String content, {
  bool canEscalate = false,
  List<Map<String, Object?>> citations = const [],
}) => {
  'id': id,
  'role': role,
  'content': content,
  'createdAt': '21122026 08:00:05',
  'citations': citations,
  'canEscalate': canEscalate,
};

const _hours = {
  'rank': 1,
  'documentId': 'd-1',
  'title': 'Opening hours',
  'sourceType': 'Faq',
  'snippet': 'Open 06:00 to 23:00.',
};

Object? _payload(String method, String path) {
  if (method == 'POST' && path.endsWith('/conversations')) {
    return {'id': 'conv-1', 'title': 'New chat', 'status': 'Open'};
  }
  if (method == 'POST' && path.endsWith('/messages')) {
    return {
      'userMessageId': 'q-1',
      'assistantMessage': _message(
        'a-1',
        'Assistant',
        'We open at 6 [1].',
        citations: [_hours],
      ),
    };
  }
  // Newest first, as the API sends them.
  return {
    'items': [
      _message('a-1', 'Assistant', 'We open at 6 [1].', citations: [_hours]),
      _message('q-1', 'User', 'When do you open?'),
    ],
    'nextCursor': null,
  };
}

FakeHttpAdapter _failing(int status, String code) => FakeHttpAdapter(
  (_) => jsonBody(status, {
    'status': false,
    'message': 'x',
    'code': code,
    'errors': null,
    'payload': null,
  }),
);

void main() {
  /// The repository the chat uses in the real build.
  AssistantRepository repo(FakeHttpAdapter adapter) =>
      apiContainer(adapter).read(assistantRepositoryProvider);

  test('asking returns the conversation oldest first with citations', () async {
    final conversation = await repo(okAdapter(_payload))
        .ask(conversationId: null, question: 'When do you open?');

    expect(conversation.id, 'conv-1');
    expect([for (final m in conversation.messages) m.id], ['q-1', 'a-1']);
    final answer = conversation.messages.last;
    expect(answer.role, AssistantRole.assistant);
    expect(answer.citations.single.rank, 1);
    expect(answer.citations.single.title, 'Opening hours');
    expect(answer.citations.single.kind, 'Faq');
    expect(answer.citations.single.excerpt, 'Open 06:00 to 23:00.');
    expect(answer.isLowConfidence, isFalse);
  });

  test('an answer that can escalate is low confidence, a question is not', () {
    final adapter = okAdapter(
      (method, path) => path.endsWith('/messages')
          ? {
              'items': [
                _message('a-1', 'Assistant', 'Not sure.', canEscalate: true),
                _message('q-1', 'User', 'Hi', canEscalate: true),
              ],
              'nextCursor': null,
            }
          : null,
    );
    return repo(adapter).conversation('conv-1').then((c) {
      expect(c.messages.first.isLowConfidence, isFalse);
      expect(c.messages.last.isLowConfidence, isTrue);
    });
  });

  test('a conversation reads every page of messages', () async {
    final adapter = FakeHttpAdapter((request) {
      final next = request.queryParameters['cursor'] == 'c2';
      return jsonBody(
        200,
        ok({
          'items': [
            next
                ? _message('q-1', 'User', 'first')
                : _message('a-1', 'Assistant', 'second'),
          ],
          'nextCursor': next ? null : 'c2',
        }),
      );
    });

    final c = await repo(adapter).conversation('conv-1');

    expect([for (final m in c.messages) m.content], ['first', 'second']);
  });

  test('failures map to what the member is told', () async {
    Future<AssistantFailure> failure(int status, String code) async {
      try {
        await repo(_failing(status, code))
            .ask(conversationId: 'conv-1', question: 'Hi');
      } on AssistantException catch (e) {
        return e.failure;
      }
      fail('expected a failure');
    }

    expect(
      await failure(429, 'Assistant.RateLimited'),
      AssistantFailure.rateLimited,
    );
    expect(
      await failure(429, 'Assistant.BudgetExceeded'),
      AssistantFailure.budgetExceeded,
    );
    expect(
      await failure(503, 'Assistant.Unavailable'),
      AssistantFailure.unavailable,
    );
    expect(await failure(404, 'Assistant.ConversationNotFound'), isNotNull);
  });

  /// An adapter for a conversation with one question and a staff request.
  FakeHttpAdapter staff({
    required String status,
    bool conflict = false,
    String question = 'When do you open?',
  }) => FakeHttpAdapter((request) {
    final path = request.path;
    if (request.method == 'POST' && path.endsWith('/escalations')) {
      return conflict
          ? jsonBody(409, {
              'status': false,
              'message': 'x',
              'code': 'Escalation.AlreadyOpen',
              'errors': null,
              'payload': null,
            })
          : jsonBody(
              200,
              ok({
                'id': 'e-1',
                'status': 'Open',
                'reason': 'UserAsked',
                'createdAt': '21122026 08:01:00',
              }),
            );
    }
    if (path.endsWith('/messages')) {
      return jsonBody(
        200,
        ok({
          'items': [
            if (status == 'Answered')
              {
                ..._message('s-1', 'Staff', 'We open at 5:30.'),
                'createdAt': '21122026 09:00:00',
              },
            _message('q-1', 'User', 'When do you open?'),
          ],
          'nextCursor': null,
        }),
      );
    }
    return jsonBody(
      200,
      ok({
        'id': 'conv-1',
        'title': 'Hours',
        'status': 'Escalated',
        'escalation': {
          'id': 'e-1',
          'status': status,
          'question': question,
          'createdAt': '21122026 08:01:00',
          'answeredAt': status == 'Answered' ? '21122026 09:00:00' : null,
        },
      }),
    );
  });

  test('sending a question to staff returns the open request', () async {
    final adapter = staff(status: 'Open');

    final e = await repo(adapter).escalate('conv-1', messageId: 'q-1');

    expect(e.status, EscalationStatus.open);
    expect(e.question, 'When do you open?');
    expect(
      adapter.requests.first.path,
      '/api/v1/assistant/conversations/conv-1/escalations',
    );
  });

  test('a second send for the same question returns the request', () async {
    final e = await repo(staff(status: 'Open', conflict: true))
        .escalate('conv-1', messageId: 'q-1');

    expect(e.status, EscalationStatus.open);
  });

  test('an answered request carries the staff reply', () async {
    final e = await repo(staff(status: 'Answered'))
        .escalation('conv-1', messageId: 'q-1');

    expect(e!.status, EscalationStatus.answered);
    expect(e.reply, 'We open at 5:30.');
    expect(e.answeredAt, DateTime.utc(2026, 12, 21, 9));
  });

  test('another question has no request', () async {
    final e = await repo(staff(status: 'Open', question: 'Something else'))
        .escalation('conv-1', messageId: 'q-1');

    expect(e, isNull);
  });
}
