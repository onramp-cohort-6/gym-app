import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/chats/channel_providers.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_providers.dart';
import 'package:gymhive/infrastructure/api/chat_api.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart'
    show partnersApiProvider;
import 'package:gymhive/infrastructure/api/realtime_api.dart';

/// One direct chat with a partner. It is read when the page opens, when the
/// member pulls and when a live event says it changed.
final directChatProvider = AsyncNotifierProvider.autoDispose
    .family<DirectChatNotifier, DirectChatState, String>(
      DirectChatNotifier.new,
      // The page has its own "Try again".
      retry: (_, _) => null,
    );

class DirectChatNotifier extends AsyncNotifier<DirectChatState> {
  DirectChatNotifier(this.conversationId);

  final String conversationId;

  /// Counts the chats read. This object outlives a gym switch, so an answer
  /// that arrives later checks it still has its chat.
  int _chat = 0;
  bool _isRefreshing = false;
  bool _refreshAgain = false;

  ChatApi get _api => ref.read(chatApiProvider);

  @override
  Future<DirectChatState> build() async {
    _chat++;
    ref.watch(activeGymIdProvider);
    final live = ref.watch(realtimeClientProvider).events.listen((event) {
      if (event.type == RealtimeEventType.refresh ||
          event.conversationId == conversationId) {
        _refresh();
      }
    });
    ref.onDispose(live.cancel);
    final loaded = await _load();
    _markRead();
    return loaded;
  }

  Future<DirectChatState> _load() async {
    // One after the other, so a failure is one [ApiException].
    final conversation = await _api.conversation(conversationId);
    final page = await _api.messages(conversationId);
    final partnerId = conversation.partner?.userId;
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

  /// Reads the newest messages into the open chat and keeps the older ones.
  /// One read at a time; an event during it asks for one more.
  Future<void> _refresh() async {
    if (_isRefreshing) {
      _refreshAgain = true;
      return;
    }
    _isRefreshing = true;
    final chat = _chat;
    try {
      do {
        _refreshAgain = false;
        final fresh = await _load();
        final current = ref.mounted && chat == _chat ? state.value : null;
        if (current == null) return;
        final known = {for (final m in current.messages) m.id};
        // Nothing in common: more than a page was missed, so the older
        // messages are loaded again from here instead of leaving a hole.
        final isJoined = fresh.messages.any((m) => known.contains(m.id));
        state = AsyncData(
          isJoined
              ? fresh.copyWith(
                  messages: _merged(current.messages, fresh.messages),
                  nextCursor: () => current.nextCursor,
                  isLoadingOlder: current.isLoadingOlder,
                )
              : fresh,
        );
        if (fresh.messages.any((m) => !m.isMine && !known.contains(m.id))) {
          _markRead();
        }
      } while (_refreshAgain);
    } on ApiException {
      // The messages on screen stay; the next event or a pull reads again.
    } finally {
      _isRefreshing = false;
    }
  }

  /// Both lists by id, the [newer] version winning, oldest first.
  static List<ChatMessage> _merged(
    List<ChatMessage> older,
    List<ChatMessage> newer,
  ) => _oldestFirst(
    {
      for (final m in older) m.id: m,
      for (final m in newer) m.id: m,
    }.values.toList(),
  );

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
          // The live event may have brought it already.
          messages: _merged(latest.messages, [
            _message(sent, latest.partnerId),
          ]),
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
