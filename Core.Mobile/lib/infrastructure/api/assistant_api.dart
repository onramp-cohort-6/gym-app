import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/paging.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/core/paging.dart' show CursorPage;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        AssistantConversationCreatedDto,
        AssistantConversationDto,
        AssistantConversationStatus,
        AssistantConversationStatusKnown,
        AssistantConversationStatusUnknown,
        AssistantConversationStatusValue,
        AssistantEscalationSummaryDto,
        AssistantMessageDto,
        AssistantReplyDto,
        AssistantRole,
        AssistantRoleKnown,
        AssistantRoleUnknown,
        AssistantRoleValue,
        CitationDto,
        EscalationCreatedDto,
        EscalationReason,
        EscalationReasonKnown,
        EscalationReasonUnknown,
        EscalationReasonValue,
        EscalationStatus,
        EscalationStatusKnown,
        EscalationStatusUnknown,
        EscalationStatusValue,
        KnowledgeSourceType,
        KnowledgeSourceTypeKnown,
        KnowledgeSourceTypeUnknown,
        KnowledgeSourceTypeValue;

/// The member's gym assistant (M11, `/assistant/conversations`). Every method throws [ApiException] on failure.
///
/// Serves `AssistantRepository` (#77, #78): `ask` is [ask], `conversation` is [conversation] plus [messages],
/// `escalate` is [escalate]. `escalation` reads the conversation's `escalation` summary ([conversation]); the
/// summary has no message id, so "the request for this question" is the conversation's one open request. A
/// second [escalate] while one is open is a 409 `Escalation.AlreadyOpen`, not the existing request. The staff
/// escalation queue (`/assistant/escalations`, `knowledge.manage`) and the knowledge routes are the dashboard's.
class AssistantApi {
  AssistantApi(this._client);

  final M11AiClient _client;

  /// Starts an empty conversation.
  Future<AssistantConversationCreatedDto> start() => guard(
    () async => requirePayload((await _client.assistantCreate()).payload),
  );

  /// Asks [question] (max 1000 characters) in [conversationId], or in a new conversation when it is null
  /// (then [start] runs first, so a failed question leaves an empty conversation). Answers the conversation id
  /// with the reply. 429 `Assistant.RateLimited` or `Assistant.BudgetExceeded`, 503 `Assistant.Unavailable`.
  Future<({String conversationId, AssistantReplyDto reply})> ask({
    required String? conversationId,
    required String question,
  }) async {
    final id = conversationId ?? (await start()).id;
    final reply = await guard(
      () async => requirePayload(
        (await _client.assistantSend(
          id: id,
          body: SendAssistantMessageRequest(content: question),
        )).payload,
      ),
    );
    return (conversationId: id, reply: reply);
  }

  /// The conversation's title, status and escalation summary. 404 `Assistant.ConversationNotFound`.
  Future<AssistantConversationDto> conversation(String id) => guard(
    () async => requirePayload(
      (await _client.assistantGetConversation(id: id)).payload,
    ),
  );

  /// One page of messages, newest first. [cursor] is the previous page's `nextCursor`.
  Future<CursorPage<AssistantMessageDto>> messages(
    String conversationId, {
    String? cursor,
    int? take,
  }) => guard(() async {
    final page = requirePayload(
      (await _client.assistantGetMessages(
        id: conversationId,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: page.items, nextCursor: page.nextCursor);
  });

  /// Sends the member's question [messageId] to staff.
  Future<EscalationCreatedDto> escalate(
    String conversationId, {
    required String messageId,
  }) => guard(
    () async => requirePayload(
      (await _client.assistantEscalate(
        id: conversationId,
        body: CreateEscalationRequest(messageId: messageId),
      )).payload,
    ),
  );
}

final assistantApiProvider = Provider<AssistantApi>(
  (ref) => AssistantApi(ref.watch(gymApiProvider).m11Ai),
);

extension AssistantMessageDtoDates on AssistantMessageDto {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);
}

extension AssistantEscalationSummaryDtoDates on AssistantEscalationSummaryDto {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);
  DateTime? get answeredAtUtc => parseApiTimestampOrNull(answeredAt);
}

extension EscalationCreatedDtoDates on EscalationCreatedDto {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);
}
