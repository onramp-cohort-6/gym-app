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
        ChatMessageDto,
        ConversationDto,
        ConversationListItemDto,
        ConversationType,
        ConversationTypeKnown,
        ConversationTypeUnknown,
        ConversationTypeValue,
        LastMessageDto,
        MemberRef,
        MessageStatus,
        MessageStatusKnown,
        MessageStatusUnknown,
        MessageStatusValue,
        ReplyToStoryDto;

/// The member's chats (M8): the General channel and partner DMs. Every method throws [ApiException] on
/// failure.
///
/// Serves `ChatsRepository` (#105): `conversations()` is [conversations], `markRead` is [markRead]; and
/// `ChannelRepository` (#104, #112): `load` is [conversation] plus [messages], `send` is [send],
/// `deleteMessage` is [deleteMessage] (the API also needs the conversation id), `setMuted` is [setMuted].
/// `incoming` is `RealtimeClient.events`. Staff moderation (hide, restore) and the partner routes
/// are not here.
class ChatApi {
  ChatApi(this._client);

  final M8ChatAndTrainTogetherClient _client;

  /// One page of conversations, newest activity first. [cursor] is the previous page's `nextCursor`.
  Future<CursorPage<ConversationListItemDto>> conversations({
    ConversationType? type,
    String? cursor,
    int? take,
  }) => guard(() async {
    final page = requirePayload(
      (await _client.conversationsListGetConversations(
        type: type,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: page.items, nextCursor: page.nextCursor);
  });

  /// One conversation's header: type, partner, read-only and mute state, the partner's last read time.
  Future<ConversationDto> conversation(String id) => guard(
    () async =>
        requirePayload((await _client.conversationsGet(id: id)).payload),
  );

  /// One page of messages. [cursor] is the previous page's `nextCursor`.
  Future<CursorPage<ChatMessageDto>> messages(
    String conversationId, {
    String? cursor,
    int? take,
  }) => guard(() async {
    final page = requirePayload(
      (await _client.conversationsGetMessages(
        id: conversationId,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: page.items, nextCursor: page.nextCursor);
  });

  /// Sends a message (max 2000 characters). [replyToStoryId] is for partners only. 409 `Conversation.ReadOnly`.
  Future<ChatMessageDto> send(
    String conversationId,
    String body, {
    String? replyToStoryId,
  }) => guard(
    () async => requirePayload(
      (await _client.conversationsSend(
        id: conversationId,
        body: SendMessageRequest(body: body, replyToStoryId: replyToStoryId),
      )).payload,
    ),
  );

  /// Deletes the member's own message (soft delete: its body comes back empty).
  Future<void> deleteMessage(String conversationId, String messageId) async {
    await guard(
      () => _client.conversationsDeleteMessage(
        id: conversationId,
        messageId: messageId,
      ),
    );
  }

  /// Unread messages over all conversations, for the tab badge (the server caps it at 99).
  Future<int> unreadCount() => guard(
    () async => requirePayload(
      (await _client.conversationsListGetUnreadCount()).payload,
    ).total,
  );

  /// Marks the conversation read. Answers the new last-read time (UTC).
  Future<DateTime> markRead(String conversationId) => guard(
    () async => parseApiTimestamp(
      requirePayload(
        (await _client.conversationsMarkRead(id: conversationId)).payload,
      ).lastReadAt,
    ),
  );

  Future<void> setMuted(String conversationId, {required bool muted}) async {
    await guard(
      () => muted
          ? _client.conversationsMute(id: conversationId)
          : _client.conversationsUnmute(id: conversationId),
    );
  }
}

final chatApiProvider = Provider<ChatApi>(
  (ref) => ChatApi(ref.watch(gymApiProvider).m8ChatAndTrainTogether),
);

extension ConversationListItemDtoDates on ConversationListItemDto {
  DateTime get lastActivityAtUtc => parseApiTimestamp(lastActivityAt);
}

extension LastMessageDtoDates on LastMessageDto {
  DateTime get sentAtUtc => parseApiTimestamp(sentAt);
}

extension ChatMessageDtoDates on ChatMessageDto {
  DateTime get sentAtUtc => parseApiTimestamp(sentAt);
}

extension ConversationDtoDates on ConversationDto {
  DateTime? get partnerLastReadAtUtc =>
      parseApiTimestampOrNull(partnerLastReadAt);
}
