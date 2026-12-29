import 'dart:async';

import 'package:gymhive/features/chats/channel_repository.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_repository.dart';
import 'package:gymhive/infrastructure/api/chat_api.dart' as api;
import 'package:gymhive/infrastructure/api/gyms_api.dart' show GymsApi;
import 'package:gymhive/infrastructure/api/realtime_api.dart';

/// The Chats tab over `GET /conversations` and `PUT /conversations/{id}/read`.
class RealChatsRepository implements ChatsRepository {
  RealChatsRepository(this._api);

  final api.ChatApi _api;

  /// The most pages read for the list; a member has few conversations.
  static const _maxPages = 5;

  @override
  Future<List<ConversationSummary>> conversations() async {
    final items = <api.ConversationListItemDto>[];
    String? cursor;
    for (var page = 0; page < _maxPages; page++) {
      final result = await _api.conversations(cursor: cursor);
      items.addAll(result.items);
      cursor = result.nextCursor;
      if (cursor == null) break;
    }
    return [
      for (final c in items)
        ConversationSummary(
          id: c.id,
          type: c.type == api.ConversationType.general
              ? ConversationType.gymChannel
              : ConversationType.direct,
          title: c.type == api.ConversationType.general
              ? (c.name ?? '')
              : (c.partner?.displayName ?? ''),
          unreadCount: c.unreadCount,
          lastMessage: c.lastMessage?.bodyPreview,
          lastMessageAt: c.lastActivityAtUtc.toLocal(),
          isLastMessageDeleted:
              c.lastMessage != null &&
              c.lastMessage!.status != api.MessageStatus.sent,
          isMuted: c.isMuted,
          isReadOnly: c.isReadOnly,
        ),
    ];
  }

  @override
  Future<int> unreadCount() => _api.unreadCount();

  @override
  Future<void> markRead(String conversationId) async {
    await _api.markRead(conversationId);
  }
}

/// The General channel over the chat routes. The channel is the gym's
/// `General` conversation; the member's own messages are told apart by user id.
class RealChannelRepository implements ChannelRepository {
  RealChannelRepository(this._api, this._gyms, this._events);

  final api.ChatApi _api;
  final GymsApi _gyms;
  final Stream<RealtimeEvent> _events;
  String? _me;

  @override
  Future<ChannelState> load() async {
    // One after the other, so a failure is one [ApiException].
    _me ??= (await _gyms.profile()).userId;
    final list = await _api.conversations(type: api.ConversationType.general);
    final id = list.items.firstOrNull?.id;
    if (id == null) {
      throw const api.ApiException(
        kind: api.ApiFailureKind.response,
        status: 404,
        code: 'Conversation.NotFound',
      );
    }
    final header = await _api.conversation(id);
    final page = await latest(id);
    return ChannelState(
      conversationId: id,
      messages: page.messages,
      isMuted: header.isMuted,
      nextCursor: page.nextCursor,
    );
  }

  @override
  Future<ChannelPage> latest(String conversationId) async =>
      _page(await _api.messages(conversationId));

  @override
  Future<ChannelPage> older(String conversationId, String cursor) async =>
      _page(await _api.messages(conversationId, cursor: cursor));

  /// The API answers newest first; the app keeps oldest first.
  ChannelPage _page(api.CursorPage<api.ChatMessageDto> page) => ChannelPage(
    messages: [for (final m in page.items.reversed) _message(m)],
    nextCursor: page.nextCursor,
  );

  ChatMessage _message(api.ChatMessageDto dto) => ChatMessage(
    id: dto.id,
    senderId: dto.senderUserId,
    senderName: dto.senderName,
    body: dto.body,
    sentAt: dto.sentAtUtc.toLocal(),
    isMine: dto.senderUserId == _me,
    isDeleted: dto.status != api.MessageStatus.sent,
  );

  @override
  Future<ChatMessage> send(String conversationId, String body) async =>
      _message(await _api.send(conversationId, body));

  @override
  Future<void> deleteMessage(String conversationId, String messageId) =>
      _api.deleteMessage(conversationId, messageId);

  @override
  Future<void> setMuted(String conversationId, {required bool muted}) =>
      _api.setMuted(conversationId, muted: muted);

  @override
  Stream<String?> changes(String conversationId) => _events
      .where(
        (e) =>
            e.type == RealtimeEventType.refresh ||
            ((e.type == RealtimeEventType.messageCreated ||
                    e.type == RealtimeEventType.messageDeleted) &&
                e.conversationId == conversationId),
      )
      .map(
        (e) =>
            e.type == RealtimeEventType.messageDeleted &&
                e.payload['status'] != 'Sent'
            ? e.payload['messageId'] as String?
            : null,
      );
}
