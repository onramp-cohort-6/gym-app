/// What a conversation is. Shaped like `Conversations.Type` of the ER v4.2:
/// the gym's General channel or a direct chat (partners).
enum ConversationType { gymChannel, direct }

/// One row of the Chats tab. Shaped like a `Conversations` row plus the
/// member's `ConversationParticipants` state (unread, muted).
class ConversationSummary {
  const ConversationSummary({
    required this.id,
    required this.type,
    required this.title,
    required this.unreadCount,
    this.lastMessage,
    this.lastMessageAt,
    this.isMuted = false,
    this.isReadOnly = false,
  });

  final String id;
  final ConversationType type;

  /// The channel name, or the other member's name for a direct chat.
  final String title;
  final int unreadCount;
  final String? lastMessage;
  final DateTime? lastMessageAt;
  final bool isMuted;

  /// A partnership ended: history stays, sending is off.
  final bool isReadOnly;

  ConversationSummary copyWith({int? unreadCount, bool? isMuted}) =>
      ConversationSummary(
        id: id,
        type: type,
        title: title,
        unreadCount: unreadCount ?? this.unreadCount,
        lastMessage: lastMessage,
        lastMessageAt: lastMessageAt,
        isMuted: isMuted ?? this.isMuted,
        isReadOnly: isReadOnly,
      );
}

/// Which conversations the tab lists.
enum ChatFilter { all, channels, partners }
