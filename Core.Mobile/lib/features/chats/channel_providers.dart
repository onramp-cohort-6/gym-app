import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/chats/channel_repository.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_providers.dart';
import 'package:gymhive/features/chats/chats_real_repositories.dart';
import 'package:gymhive/infrastructure/api/chat_api.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart' show gymsApiProvider;
import 'package:gymhive/infrastructure/api/realtime_api.dart';

/// The gym's General channel. A gym switch gets a new repository, so the
/// channel of the gym that was left is dropped and read again.
final channelRepositoryProvider = Provider<ChannelRepository>((ref) {
  ref.watch(activeGymIdProvider);
  return RealChannelRepository(
    ref.watch(chatApiProvider),
    ref.watch(gymsApiProvider),
    ref.watch(realtimeClientProvider).events,
  );
});

final channelProvider =
    AsyncNotifierProvider.autoDispose<ChannelNotifier, ChannelState>(
      ChannelNotifier.new,
      // The page has its own "Try again".
      retry: (_, _) => null,
    );

/// Why a send did not go through.
enum SendResult { sent, failed }

class ChannelNotifier extends AsyncNotifier<ChannelState> {
  bool _isRefreshing = false;
  bool _refreshAgain = false;

  /// Counts the channels read. This object outlives a gym switch, so an answer
  /// that arrives later checks it still has its channel.
  int _chat = 0;

  /// The tabs stay alive, so a message is read only while the page is seen.
  bool _isVisible = true;
  bool _hasUnseen = false;

  ChannelRepository get _repository => ref.read(channelRepositoryProvider);

  @override
  Future<ChannelState> build() async {
    _chat++;
    _hasUnseen = false;
    // The channel belongs to one gym: a switch rebuilds it for the new gym.
    ref.watch(activeGymIdProvider);
    final repository = ref.watch(channelRepositoryProvider);
    final loaded = await repository.load();
    final live = repository.changes(loaded.conversationId).listen((removed) {
      if (removed != null) _markDeleted(removed);
      unawaited(_refresh());
    });
    ref.onDispose(live.cancel);
    // Opening the channel reads it.
    _readIfSeen(loaded.conversationId);
    return loaded;
  }

  /// Told by the page: false while another tab or screen covers it.
  void setVisible({required bool isVisible}) {
    _isVisible = isVisible;
    final current = state.value;
    if (isVisible && _hasUnseen && current != null) {
      _hasUnseen = false;
      unawaited(_markRead(current.conversationId));
    }
  }

  void _readIfSeen(String id) {
    if (_isVisible) {
      unawaited(_markRead(id));
    } else {
      _hasUnseen = true;
    }
  }

  void _markDeleted(String messageId) {
    final current = state.value;
    if (current == null) return;
    state = AsyncData(
      current.copyWith(
        messages: [
          for (final m in current.messages)
            m.id == messageId ? m.asDeleted() : m,
        ],
      ),
    );
  }

  Future<void> _markRead(String id) async {
    final keepAlive = ref.keepAlive();
    try {
      await ref.read(chatsRepositoryProvider).markRead(id);
    } on ApiException {
      // The badge stays until the next refresh.
    } finally {
      keepAlive.close();
    }
    if (ref.mounted) ref.invalidate(conversationsProvider);
  }

  /// Reads the newest page into the open channel and keeps the older
  /// messages. One read at a time; an event during it asks for one more.
  Future<void> _refresh() async {
    if (_isRefreshing) {
      _refreshAgain = true;
      return;
    }
    _isRefreshing = true;
    try {
      do {
        _refreshAgain = false;
        final chat = _chat;
        final current = state.value;
        if (current == null) return;
        final page = await _repository.latest(current.conversationId);
        if (!ref.mounted) return;
        // The gym changed while this was read.
        if (chat != _chat) continue;
        final latest = state.value;
        if (latest == null) return;
        final known = {for (final m in latest.messages) m.id};
        final isJoined = page.messages.any((m) => known.contains(m.id));
        // Nothing in common: more than a page was missed, so the older
        // messages are read again from here instead of leaving a hole.
        state = AsyncData(
          isJoined
              ? latest.copyWith(
                  messages: _merged(latest.messages, page.messages),
                )
              : latest.copyWith(
                  messages: page.messages,
                  nextCursor: () => page.nextCursor,
                ),
        );
        if (page.messages.any((m) => !m.isMine && !known.contains(m.id))) {
          _readIfSeen(latest.conversationId);
        }
      } while (_refreshAgain);
    } on ApiException {
      // The messages on screen stay; the next event or a pull reads again.
    } finally {
      _isRefreshing = false;
    }
  }

  /// Pull to refresh.
  Future<void> refresh() => _refresh();

  /// Both lists by id, the [newer] version winning, oldest first.
  static List<ChatMessage> _merged(
    List<ChatMessage> older,
    List<ChatMessage> newer,
  ) => ({
    for (final m in older) m.id: m,
    for (final m in newer) m.id: m,
  }.values.toList()..sort((a, b) => a.sentAt.compareTo(b.sentAt)));

  /// Adds the page before the oldest message shown. False when it could not be
  /// read.
  Future<bool> loadOlder() async {
    final current = state.value;
    final cursor = current?.nextCursor;
    if (current == null || cursor == null || current.isLoadingOlder) {
      return true;
    }
    state = AsyncData(current.copyWith(isLoadingOlder: true));
    final chat = _chat;
    try {
      final page = await _repository.older(current.conversationId, cursor);
      if (!ref.mounted || chat != _chat) return true;
      final latest = state.value ?? current;
      state = AsyncData(
        latest.copyWith(
          messages: _merged(page.messages, latest.messages),
          nextCursor: () => page.nextCursor,
          isLoadingOlder: false,
        ),
      );
      return true;
    } on ApiException {
      if (!ref.mounted || chat != _chat) return true;
      state = AsyncData(
        (state.value ?? current).copyWith(isLoadingOlder: false),
      );
      return false;
    }
  }

  Future<SendResult> send(String text) async {
    final body = text.trim();
    final current = state.value;
    if (body.isEmpty || body.length > messageMaxLength || current == null) {
      return SendResult.failed;
    }
    final chat = _chat;
    try {
      final message = await _repository.send(current.conversationId, body);
      if (!ref.mounted || chat != _chat) return SendResult.sent;
      final latest = state.value ?? current;
      state = AsyncData(
        // The live event may have brought it already.
        latest.copyWith(messages: _merged(latest.messages, [message])),
      );
      ref.invalidate(conversationsProvider);
      return SendResult.sent;
    } on Object {
      return SendResult.failed;
    }
  }

  Future<bool> delete(String messageId) async {
    final current = state.value;
    if (current == null) return false;
    final chat = _chat;
    try {
      await _repository.deleteMessage(current.conversationId, messageId);
    } on Object {
      return false;
    }
    if (ref.mounted && chat == _chat) _markDeleted(messageId);
    return true;
  }

  Future<bool> toggleMute() async {
    final current = state.value;
    if (current == null) return false;
    final muted = !current.isMuted;
    final chat = _chat;
    try {
      await _repository.setMuted(current.conversationId, muted: muted);
    } on Object {
      return false;
    }
    if (!ref.mounted || chat != _chat) return true;
    state = AsyncData((state.value ?? current).copyWith(isMuted: muted));
    // The list shows the muted icon and no badge count.
    ref.invalidate(conversationsProvider);
    return true;
  }
}
