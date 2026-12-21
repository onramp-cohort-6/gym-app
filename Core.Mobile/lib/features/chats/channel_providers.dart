import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/chats/channel_repository.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_providers.dart';

/// The id of the gym's General channel (`Conversations.Type = GymChannel`).
const generalConversationId = 'general';

/// Echo after 1 second, so one phone shows the "other phone" behaviour the
/// ticket asks for until the real hub exists.
final channelRepositoryProvider = Provider<ChannelRepository>((ref) {
  // One channel per gym: a gym switch gets a new repository, so the channel
  // of the gym that was left is dropped and loaded again.
  ref.watch(activeGymIdProvider);
  return FakeChannelRepository(
    echoAfter: const Duration(seconds: 1),
    store: ref.watch(chatStoreProvider),
  );
});

final channelProvider =
    AsyncNotifierProvider.autoDispose<ChannelNotifier, ChannelState>(
      ChannelNotifier.new,
    );

/// Why a send did not go through.
enum SendResult { sent, failed }

class ChannelNotifier extends AsyncNotifier<ChannelState> {
  bool _isDisposed = false;

  @override
  Future<ChannelState> build() async {
    // The channel belongs to one gym: a switch rebuilds it for the new gym.
    ref.watch(activeGymIdProvider);
    final repository = ref.watch(channelRepositoryProvider);
    final subscription = repository
        .incoming(generalConversationId)
        .listen(_receive);
    ref.onDispose(() {
      _isDisposed = true;
      subscription.cancel();
    });
    final loaded = await repository.load(generalConversationId);
    // Opening the channel reads it.
    unawaited(_markRead());
    return loaded;
  }

  Future<void> _markRead() async {
    try {
      await ref.read(chatsRepositoryProvider).markRead(generalConversationId);
    } on Object {
      // The badge stays until the next refresh.
    }
    if (!_isDisposed) ref.invalidate(conversationsProvider);
  }

  void _receive(ChatMessage message) {
    final current = state.value;
    if (current == null) return;
    state = AsyncData(
      current.copyWith(messages: [...current.messages, message]),
    );
  }

  Future<SendResult> send(String text) async {
    final body = text.trim();
    final current = state.value;
    if (body.isEmpty || body.length > messageMaxLength || current == null) {
      return SendResult.failed;
    }
    try {
      final message = await ref
          .read(channelRepositoryProvider)
          .send(generalConversationId, body);
      final latest = state.value ?? current;
      state = AsyncData(
        latest.copyWith(messages: [...latest.messages, message]),
      );
      return SendResult.sent;
    } on Object {
      return SendResult.failed;
    }
  }

  Future<bool> delete(String messageId) async {
    try {
      await ref.read(channelRepositoryProvider).deleteMessage(messageId);
    } on Object {
      return false;
    }
    final current = state.value;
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
      await ref
          .read(channelRepositoryProvider)
          .setMuted(generalConversationId, muted: muted);
    } on Object {
      return false;
    }
    state = AsyncData(current.copyWith(isMuted: muted));
    // The list shows the muted icon and no badge count.
    if (!_isDisposed) ref.invalidate(conversationsProvider);
    return true;
  }
}
