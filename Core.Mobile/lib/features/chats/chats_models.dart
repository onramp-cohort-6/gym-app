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
    this.isLastMessageDeleted = false,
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

  /// The last message was deleted or hidden, so there is no text to preview.
  final bool isLastMessageDeleted;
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
        isLastMessageDeleted: isLastMessageDeleted,
        isMuted: isMuted ?? this.isMuted,
        isReadOnly: isReadOnly,
      );
}

/// Which conversations the tab lists.
enum ChatFilter { all, channels, partners }

/// Longest message the API accepts (`Messages.Body`).
const messageMaxLength = 2000;

/// One message. Shaped like a `Messages` row; a deleted message keeps its row
/// and shows as deleted (the body is blanked by the API).
class ChatMessage {
  const ChatMessage({
    required this.id,
    required this.senderId,
    required this.senderName,
    required this.body,
    required this.sentAt,
    required this.isMine,
    this.isDeleted = false,
    this.isStoryReply = false,
  });

  final String id;
  final String senderId;
  final String senderName;
  final String body;
  final DateTime sentAt;
  final bool isMine;
  final bool isDeleted;

  /// Sent as an answer to a story (direct chats only).
  final bool isStoryReply;

  ChatMessage asDeleted() => ChatMessage(
    id: id,
    senderId: senderId,
    senderName: senderName,
    body: '',
    sentAt: sentAt,
    isMine: isMine,
    isDeleted: true,
  );
}

/// The open channel: its messages (oldest first), where the member stopped
/// reading, and whether it is muted.
class ChannelState {
  const ChannelState({
    required this.conversationId,
    required this.messages,
    required this.isMuted,
    this.lastReadAt,
    this.nextCursor,
    this.isLoadingOlder = false,
  });

  final String conversationId;
  final List<ChatMessage> messages;
  final bool isMuted;

  /// Messages from others after this are unread (`LastReadAt`).
  final DateTime? lastReadAt;

  /// More messages before the oldest one here.
  final String? nextCursor;
  final bool isLoadingOlder;

  ChannelState copyWith({
    List<ChatMessage>? messages,
    bool? isMuted,
    String? Function()? nextCursor,
    bool? isLoadingOlder,
  }) => ChannelState(
    conversationId: conversationId,
    messages: messages ?? this.messages,
    isMuted: isMuted ?? this.isMuted,
    lastReadAt: lastReadAt,
    nextCursor: nextCursor == null ? this.nextCursor : nextCursor(),
    isLoadingOlder: isLoadingOlder ?? this.isLoadingOlder,
  );
}

/// An open direct chat: the partner, what the member may do and the messages,
/// oldest first.
class DirectChatState {
  const DirectChatState({
    required this.partnerId,
    required this.partnerName,
    required this.isReadOnly,
    required this.isMuted,
    required this.messages,
    this.partnerReadAt,
    this.nextCursor,
    this.isLoadingOlder = false,
  });

  final String? partnerId;
  final String partnerName;

  /// The partnership ended: history stays, sending is off.
  final bool isReadOnly;
  final bool isMuted;
  final List<ChatMessage> messages;
  final DateTime? partnerReadAt;

  /// More messages before the oldest one here.
  final String? nextCursor;
  final bool isLoadingOlder;

  /// The member's newest message the partner has read, which shows "Seen".
  String? get seenMessageId {
    final readAt = partnerReadAt;
    if (readAt == null) return null;
    return messages
        .where((m) => m.isMine && !m.isDeleted && !m.sentAt.isAfter(readAt))
        .lastOrNull
        ?.id;
  }

  DirectChatState copyWith({
    bool? isMuted,
    List<ChatMessage>? messages,
    String? Function()? nextCursor,
    bool? isLoadingOlder,
  }) => DirectChatState(
    partnerId: partnerId,
    partnerName: partnerName,
    isReadOnly: isReadOnly,
    isMuted: isMuted ?? this.isMuted,
    messages: messages ?? this.messages,
    partnerReadAt: partnerReadAt,
    nextCursor: nextCursor == null ? this.nextCursor : nextCursor(),
    isLoadingOlder: isLoadingOlder ?? this.isLoadingOlder,
  );
}
