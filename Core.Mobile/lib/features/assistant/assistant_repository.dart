import 'package:gymhive/features/assistant/assistant_models.dart';
import 'package:gymhive/infrastructure/api/assistant_api.dart'
    hide AssistantRole, EscalationStatus;

/// The assistant calls the screens use. [ApiAssistantRepository] answers them
/// from the API; tests use a fake.
abstract interface class AssistantRepository {
  /// Asks a question. A null [conversationId] starts a new conversation.
  /// Returns the conversation with the new answer. Throws when it fails.
  Future<AssistantConversation> ask({
    required String? conversationId,
    required String question,
  });

  /// Throws when the conversation does not exist.
  Future<AssistantConversation> conversation(String id);

  /// The request sent for one question ([messageId], the member's message),
  /// or null when none was sent. A new question in the same conversation has
  /// its own id, so it never returns an earlier request.
  Future<Escalation?> escalation(
    String conversationId, {
    required String messageId,
  });

  /// Sends the member's question [messageId] to staff. A second call for the
  /// same question returns the existing request. Throws when it fails.
  Future<Escalation> escalate(
    String conversationId, {
    required String messageId,
  });
}

/// The assistant over the API (`/assistant/conversations`, M11.4-B and
/// M11.5-B).
///
/// A conversation has one open staff request at a time, and its summary
/// (`escalation`) is the latest one, with the text of the question but not its
/// message id: [escalation] matches it to a question by that text.
class ApiAssistantRepository implements AssistantRepository {
  ApiAssistantRepository(this._api);

  final AssistantApi _api;

  /// Messages read per page, and the most pages one conversation loads.
  static const _pageSize = 50;
  static const _maxPages = 10;

  /// The messages last seen per conversation, for when an answer arrived but
  /// the list could not be read again.
  final _known = <String, List<AssistantMessage>>{};

  @override
  Future<AssistantConversation> ask({
    required String? conversationId,
    required String question,
  }) async {
    final ({String conversationId, AssistantReplyDto reply}) sent;
    try {
      sent = await _api.ask(conversationId: conversationId, question: question);
    } on ApiException catch (error) {
      throw AssistantException(_failureOf(error));
    }
    final id = sent.conversationId;
    try {
      return await conversation(id);
    } on Object {
      // The answer is saved on the server: show it rather than ask again.
      final messages = [
        ...?_known[id],
        AssistantMessage(
          id: sent.reply.userMessageId,
          role: AssistantRole.user,
          content: question,
          createdAt: DateTime.now().toUtc(),
        ),
        _message(sent.reply.assistantMessage),
      ];
      _known[id] = messages;
      return AssistantConversation(id: id, messages: messages);
    }
  }

  @override
  Future<AssistantConversation> conversation(String id) async {
    final newestFirst = <AssistantMessageDto>[];
    String? cursor;
    for (var page = 0; page < _maxPages; page++) {
      final result = await _api.messages(id, cursor: cursor, take: _pageSize);
      newestFirst.addAll(result.items);
      cursor = result.nextCursor;
      if (cursor == null) break;
    }
    final messages = [for (final m in newestFirst.reversed) _message(m)];
    _known[id] = messages;
    return AssistantConversation(id: id, messages: messages);
  }

  @override
  Future<Escalation?> escalation(
    String conversationId, {
    required String messageId,
  }) async {
    final summary = (await _api.conversation(conversationId)).escalation;
    if (summary == null) return null;
    final messages = (await conversation(conversationId)).messages;
    final question = messages
        .where((m) => m.id == messageId && m.role == AssistantRole.user)
        .firstOrNull;
    if (question == null || question.content != summary.question) return null;
    final status = switch (summary.status) {
      EscalationStatusKnown(:final value) => switch (value) {
        EscalationStatusValue.open => EscalationStatus.open,
        EscalationStatusValue.answered => EscalationStatus.answered,
        EscalationStatusValue.closed => EscalationStatus.closed,
      },
      _ => EscalationStatus.open,
    };
    final reply = status == EscalationStatus.answered
        ? messages
              .where(
                (m) =>
                    m.role == AssistantRole.staff &&
                    !m.createdAt.isBefore(question.createdAt),
              )
              .lastOrNull
        : null;
    return Escalation(
      status: status,
      question: question.content,
      reply: reply?.content,
      answeredAt: summary.answeredAtUtc,
    );
  }

  @override
  Future<Escalation> escalate(
    String conversationId, {
    required String messageId,
  }) async {
    try {
      await _api.escalate(conversationId, messageId: messageId);
    } on ApiException catch (error) {
      // A second call for the same question returns the request it made.
      if (error.code != 'Escalation.AlreadyOpen') rethrow;
    }
    final sent = await escalation(conversationId, messageId: messageId);
    if (sent == null) throw StateError('The request was not found.');
    return sent;
  }

  static AssistantMessage _message(AssistantMessageDto dto) {
    final role = switch (dto.role) {
      AssistantRoleKnown(:final value) => switch (value) {
        AssistantRoleValue.user => AssistantRole.user,
        AssistantRoleValue.staff => AssistantRole.staff,
        AssistantRoleValue.assistant => AssistantRole.assistant,
      },
      _ => AssistantRole.assistant,
    };
    return AssistantMessage(
      id: dto.id,
      role: role,
      content: dto.content,
      createdAt: dto.createdAtUtc,
      citations: [
        for (final c in dto.citations)
          Citation(
            rank: c.rank,
            title: c.title,
            kind: _kind(c.sourceType),
            excerpt: c.snippet,
          ),
      ],
      isLowConfidence: role == AssistantRole.assistant && dto.canEscalate,
    );
  }

  static String _kind(KnowledgeSourceType type) => switch (type) {
    KnowledgeSourceTypeKnown(:final value) => value.value.toString(),
    KnowledgeSourceTypeUnknown(:final rawValue) => rawValue.toString(),
  };

  static AssistantFailure _failureOf(ApiException error) {
    final status = error.status;
    if (status == 429) {
      return error.code == 'Assistant.BudgetExceeded'
          ? AssistantFailure.budgetExceeded
          : AssistantFailure.rateLimited;
    }
    if (status != null && (status >= 500 || status == 403)) {
      return AssistantFailure.unavailable;
    }
    return AssistantFailure.offline;
  }
}
