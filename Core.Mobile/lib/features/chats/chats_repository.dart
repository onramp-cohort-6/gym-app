import 'package:gymhive/features/chats/chats_models.dart';

/// The calls the Chats tab needs: `GET /conversations` and `PUT /conversations/{id}/read`.
abstract interface class ChatsRepository {
  Future<List<ConversationSummary>> conversations();

  /// Unread messages in all conversations, for the tab badge.
  Future<int> unreadCount();

  /// Sets `LastReadAt` to now, so the unread count drops to 0.
  Future<void> markRead(String conversationId);
}
