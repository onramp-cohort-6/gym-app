import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/chats/channel_providers.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_providers.dart';
import 'package:gymhive/infrastructure/api/chat_api.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart'
    show partnersApiProvider;

/// One direct chat with a partner. It is read when the page opens and when the
/// member pulls; live messages wait for the SignalR client (#103).
final directChatProvider = AsyncNotifierProvider.autoDispose
    .family<DirectChatNotifier, DirectChatState, String>(
      DirectChatNotifier.new,
      // The page has its own "Try again".
      retry: (_, _) => null,
    );

class DirectChatNotifier extends AsyncNotifier<DirectChatState> {
  DirectChatNotifier(this.conversationId);

  final String conversationId;

  ChatApi get _api => ref.read(chatApiProvider);

  @override
  Future<DirectChatState> build() async {
    ref.watch(activeGymIdProvider);
    // One after the other, so a failure is one [ApiException].
    final conversation = await _api.conversation(conversationId);
    final page = await _api.messages(conversationId);
    final partnerId = conversation.partner?.userId;
    _markRead();
    return DirectChatState(
      partnerId: partnerId,
      partnerName: conversation.partner?.displayName ?? '',
      isReadOnly: conversation.isReadOnly,
      isMuted: conversation.isMuted,
      partnerReadAt: conversation.partnerLastReadAtUtc,
      messages: _oldestFirst([
        for (final m in page.items) _message(m, partnerId),
      ]),
      nextCursor: page.nextCursor,
    );
  }

  /// Opening a chat reads it. A failure only leaves the badge.
  Future<void> _markRead() async {
    final keepAlive = ref.keepAlive();
    try {
      await _api.markRead(conversationId);
      ref.invalidate(conversationsProvider);
    } on ApiException {
      // The unread count stays; the next open tries again.
    } finally {
      keepAlive.close();
    }
  }

  static ChatMessage _message(ChatMessageDto dto, String? partnerId) =>
      ChatMessage(
        id: dto.id,
        senderId: dto.senderUserId,
        senderName: dto.senderName,
        body: dto.body,
        sentAt: dto.sentAtUtc.toLocal(),
        isMine: dto.senderUserId != partnerId,
        isDeleted: dto.status != MessageStatus.sent,
        isStoryReply: dto.replyToStory != null,
      );

  static List<ChatMessage> _oldestFirst(List<ChatMessage> messages) =>
      messages..sort((a, b) => a.sentAt.compareTo(b.sentAt));

  /// Adds the page before the oldest message shown. False when it could not be
  /// read.
  Future<bool> loadOlder() async {
    final current = state.value;
    if (current == null ||
        current.nextCursor == null ||
        current.isLoadingOlder) {
      return true;
    }
    state = AsyncData(current.copyWith(isLoadingOlder: true));
    try {
      final page = await _api.messages(
        conversationId,
        cursor: current.nextCursor,
      );
      if (!ref.mounted) return true;
      final latest = state.value ?? current;
      state = AsyncData(
        latest.copyWith(
          messages: _oldestFirst([
            for (final m in page.items) _message(m, latest.partnerId),
            ...latest.messages,
          ]),
          nextCursor: () => page.nextCursor,
          isLoadingOlder: false,
        ),
      );
      return true;
    } on ApiException {
      if (!ref.mounted) return true;
      state = AsyncData(
        (state.value ?? current).copyWith(isLoadingOlder: false),
      );
      return false;
    }
  }

  Future<SendResult> send(String text) async {
    final body = text.trim();
    if (body.isEmpty || body.length > messageMaxLength || !state.hasValue) {
      return SendResult.failed;
    }
    try {
      final sent = await _api.send(conversationId, body);
      if (!ref.mounted) return SendResult.sent;
      final latest = state.value!;
      state = AsyncData(
        latest.copyWith(
          messages: [...latest.messages, _message(sent, latest.partnerId)],
        ),
      );
      ref.invalidate(conversationsProvider);
      return SendResult.sent;
    } on ApiException catch (error) {
      // The partnership ended while the chat was open.
      if (error.code == 'Conversation.ReadOnly' && ref.mounted) {
        ref.invalidateSelf();
      }
      return SendResult.failed;
    }
  }

  Future<bool> delete(String messageId) async {
    try {
      await _api.deleteMessage(conversationId, messageId);
    } on ApiException {
      return false;
    }
    final current = ref.mounted ? state.value : null;
    if (current != null) {
      state = AsyncData(
        current.copyWith(
          messages: [
            for (final m in current.messages)
              m.id == messageId ? m.asDeleted() : m,
          ],
        ),
      );
    }
    return true;
  }

  Future<bool> toggleMute() async {
    final current = state.value;
    if (current == null) return false;
    final muted = !current.isMuted;
    try {
      await _api.setMuted(conversationId, muted: muted);
    } on ApiException {
      return false;
    }
    if (!ref.mounted) return true;
    state = AsyncData((state.value ?? current).copyWith(isMuted: muted));
    ref.invalidate(conversationsProvider);
    return true;
  }

  /// The member's partnership behind this chat, for the "My partnership" page.
  /// Null when it cannot be read.
  Future<String?> partnershipId() async {
    try {
      final all = await ref.read(partnersApiProvider).partnerships();
      return all
          .where((p) => p.conversationId == conversationId)
          .firstOrNull
          ?.id;
    } on ApiException {
      return null;
    }
  }
}
