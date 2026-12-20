import 'package:gymhive/features/assistant/assistant_models.dart';

/// The assistant calls. No assistant endpoint exists in the S0.1 stubs; the
/// shapes follow `AssistantConversations`, `AssistantMessages` and
/// `AssistantCitations` of the ER v4.2.
abstract interface class AssistantRepository {
  /// Asks a question. A null [conversationId] starts a new conversation.
  /// Returns the conversation with the new answer. Throws when it fails.
  Future<AssistantConversation> ask({
    required String? conversationId,
    required String question,
  });

  /// Throws when the conversation does not exist.
  Future<AssistantConversation> conversation(String id);
}

/// Stands in for the API. It answers from three fake documents by keyword and
/// answers "not sure" for anything else, which is the low-confidence path.
class FakeAssistantRepository implements AssistantRepository {
  FakeAssistantRepository({
    this.latency = const Duration(milliseconds: 900),
    this.failures = 0,
    this.failWith = AssistantFailure.offline,
  });

  final Duration latency;

  /// The next [failures] calls to [ask] throw an [AssistantException] with
  /// [failWith].
  int failures;
  final AssistantFailure failWith;

  final _conversations = <String, List<AssistantMessage>>{};
  int _next = 1;

  static const _hours = Citation(
    rank: 1,
    title: 'Opening hours',
    kind: 'FAQ',
    excerpt:
        'The gym is open Monday through Saturday from 5:30 AM to 11:00 PM, '
        'and Sunday from 7:00 AM to 9:00 PM.',
  );
  static const _policy = Citation(
    rank: 2,
    title: 'Membership policy',
    kind: 'Policy',
    excerpt:
        'Pending class and personal training requests may be withdrawn at '
        'any time. Approved bookings need a cancellation request for staff '
        'review.',
  );
  static const _points = Citation(
    rank: 1,
    title: 'Points and rewards guide',
    kind: 'Guide',
    excerpt:
        'Members earn points from accepted QR check-ins (one per day), '
        'weekly attendance milestones and challenges.',
  );

  AssistantMessage _answer(String question, int id) {
    final q = question.toLowerCase();
    final now = DateTime.now();
    if (q.contains('hour') || q.contains('open') || q.contains('cancel')) {
      return AssistantMessage(
        id: 'a$id',
        role: AssistantRole.assistant,
        createdAt: now,
        content:
            'The gym is open Monday to Saturday from 5:30 AM to 11:00 PM and '
            'Sunday from 7:00 AM to 9:00 PM [1]. Approved bookings need a '
            'cancellation request for staff review [2].',
        citations: const [_hours, _policy],
      );
    }
    if (q.contains('point') || q.contains('earn')) {
      return AssistantMessage(
        id: 'a$id',
        role: AssistantRole.assistant,
        createdAt: now,
        content:
            'You earn points from accepted check-ins, one per day, from '
            'weekly attendance milestones and from challenges [1].',
        citations: const [_points],
      );
    }
    return AssistantMessage(
      id: 'a$id',
      role: AssistantRole.assistant,
      createdAt: now,
      content:
          "I could not find enough reliable information in your gym's "
          'documents to answer that.',
      isLowConfidence: true,
    );
  }

  @override
  Future<AssistantConversation> ask({
    required String? conversationId,
    required String question,
  }) async {
    await Future<void>.delayed(latency);
    if (failures > 0) {
      failures--;
      throw AssistantException(failWith);
    }
    final id = conversationId ?? 'c${_next++}';
    final messages = _conversations.putIfAbsent(id, () => []);
    final n = messages.length;
    messages
      ..add(
        AssistantMessage(
          id: 'u$n',
          role: AssistantRole.user,
          content: question,
          createdAt: DateTime.now(),
        ),
      )
      ..add(_answer(question, n + 1));
    return AssistantConversation(id: id, messages: List.of(messages));
  }

  @override
  Future<AssistantConversation> conversation(String id) async {
    await Future<void>.delayed(latency);
    final messages = _conversations[id];
    if (messages == null) throw StateError('not found');
    return AssistantConversation(id: id, messages: List.of(messages));
  }
}
