import 'dart:async';

import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_repository.dart';

/// The channel calls. There is no chat endpoint in the S0.1 stubs yet; the
/// shapes follow `Conversations`, `Messages` and `ConversationParticipants`
/// of the ER v4.2. Real time comes with the SignalR client (S0.8-M).
abstract interface class ChannelRepository {
  Future<ChannelState> load(String conversationId);

  /// Throws when the message could not be sent.
  Future<ChatMessage> send(String conversationId, String body);

  /// Deletes the member's own message.
  Future<void> deleteMessage(String messageId);

  Future<void> setMuted(String conversationId, {required bool muted});

  /// Messages sent by other members while the channel is open.
  Stream<ChatMessage> incoming(String conversationId);
}

/// Stands in for the API. It echoes: [simulateIncoming] pushes a message from
/// another member, which a test or the Dev tools can call; with
/// [echoAfter] set, every sent message is answered once after that delay.
class FakeChannelRepository implements ChannelRepository {
  FakeChannelRepository({
    this.latency = Duration.zero,
    this.echoAfter,
    DateTime? now,
    this.failSend = false,
    FakeChatStore? store,
  }) : store = store ?? FakeChatStore(),
       _messages = _sample(now ?? DateTime.now());

  final Duration latency;

  /// Shared with [FakeChatsRepository]: the mute value lives here once.
  final FakeChatStore store;
  final Duration? echoAfter;
  final bool failSend;
  final List<ChatMessage> _messages;
  final _controller = StreamController<ChatMessage>.broadcast();
  int _next = 100;

  static List<ChatMessage> _sample(DateTime now) => [
    ChatMessage(
      id: 'm1',
      senderId: 'u-nadia',
      senderName: 'Nadia Khoury',
      body:
          'Anyone joining the 7:00 AM mobility & kettlebell session tomorrow?',
      sentAt: now.subtract(const Duration(days: 1, hours: 2)),
      isMine: false,
    ),
    ChatMessage(
      id: 'm2',
      senderId: 'me',
      senderName: 'You',
      body: "Count me in! I'll be there 10 minutes early to warm up.",
      sentAt: now.subtract(const Duration(days: 1, hours: 1)),
      isMine: true,
    ),
    ChatMessage(
      id: 'm3',
      senderId: 'u-marcus',
      senderName: 'Marcus Vance',
      body: 'Platform 2 and 3 are open right now.',
      sentAt: now.subtract(const Duration(minutes: 20)),
      isMine: false,
    ),
  ];

  @override
  Future<ChannelState> load(String conversationId) async {
    await Future<void>.delayed(latency);
    return ChannelState(
      messages: List.of(_messages),
      isMuted: store.muted.contains(conversationId),
      lastReadAt: _messages[1].sentAt,
    );
  }

  @override
  Future<ChatMessage> send(String conversationId, String body) async {
    await Future<void>.delayed(latency);
    if (failSend) throw StateError('offline');
    final message = ChatMessage(
      id: 'm${_next++}',
      senderId: 'me',
      senderName: 'You',
      body: body,
      sentAt: DateTime.now(),
      isMine: true,
    );
    _messages.add(message);
    final echo = echoAfter;
    if (echo != null) {
      Timer(echo, () => simulateIncoming('Got it: $body'));
    }
    return message;
  }

  /// A message from another member appears in the open channel.
  void simulateIncoming(String body) {
    final message = ChatMessage(
      id: 'm${_next++}',
      senderId: 'u-sara',
      senderName: 'Sara Mansour',
      body: body,
      sentAt: DateTime.now(),
      isMine: false,
    );
    _messages.add(message);
    _controller.add(message);
  }

  @override
  Future<void> deleteMessage(String messageId) async {
    await Future<void>.delayed(latency);
    final i = _messages.indexWhere((m) => m.id == messageId);
    if (i != -1) _messages[i] = _messages[i].asDeleted();
  }

  @override
  Future<void> setMuted(String conversationId, {required bool muted}) async {
    await Future<void>.delayed(latency);
    if (muted) {
      store.muted.add(conversationId);
    } else {
      store.muted.remove(conversationId);
    }
  }

  @override
  Stream<ChatMessage> incoming(String conversationId) => _controller.stream;
}
