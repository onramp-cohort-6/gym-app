import 'dart:async';

import 'package:gymhive/features/chats/chats_models.dart';

/// A page of the channel's messages, oldest first, and where the older ones start.
class ChannelPage {
  const ChannelPage({required this.messages, this.nextCursor});

  final List<ChatMessage> messages;
  final String? nextCursor;
}

/// The General channel calls (`/conversations/{id}` routes). The channel's id
/// is found by the repository, not fixed in the app.
abstract interface class ChannelRepository {
  /// The channel header and its newest page.
  Future<ChannelState> load();

  Future<ChannelPage> latest(String conversationId);

  Future<ChannelPage> older(String conversationId, String cursor);

  /// Throws when the message could not be sent.
  Future<ChatMessage> send(String conversationId, String body);

  /// Deletes the member's own message.
  Future<void> deleteMessage(String conversationId, String messageId);

  Future<void> setMuted(String conversationId, {required bool muted});

  /// Fires when the channel changed on the server (a message came or went).
  /// The value is the message that was deleted or hidden, when it was one.
  Stream<String?> changes(String conversationId);
}
