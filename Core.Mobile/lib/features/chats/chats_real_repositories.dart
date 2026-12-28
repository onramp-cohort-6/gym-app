import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_repository.dart';
import 'package:gymhive/infrastructure/api/chat_api.dart' as api;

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
