import 'dart:async';

import 'package:gymhive/features/chats/channel_repository.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_repository.dart';

/// The in-memory state the fake chat repositories share, so a change made in
/// the channel (muting it) shows in the list: one mute value, not two copies.
class FakeChatStore {
  /// Ids of the conversations the member muted.
  final Set<String> muted = {};
}

/// Stands in for the API: the General channel and three partner chats, with
/// unread counts, kept in memory so marking one read sticks.
class FakeChatsRepository implements ChatsRepository {
  FakeChatsRepository({
    this.latency = const Duration(milliseconds: 600),
    DateTime? now,
    String? gymId,
    FakeChatStore? store,
    List<ConversationSummary>? conversations,
  }) : store = store ?? FakeChatStore(),
       _items = conversations ?? _sample(now ?? DateTime.now(), gymId);

  final Duration latency;
  final FakeChatStore store;
  List<ConversationSummary> _items;

  static List<ConversationSummary> _sample(DateTime now, String? gymId) =>
      gymId == null || gymId == 'g1' ? _gymOne(now) : _otherGym(now);

  /// What a second demo gym has: its own General channel and partner.
  static List<ConversationSummary> _otherGym(DateTime now) => [
    ConversationSummary(
      id: 'general',
      type: ConversationType.gymChannel,
      title: 'General',
      unreadCount: 0,
      lastMessage: 'Coach Omar: Rowing machines are back from service',
      lastMessageAt: now.subtract(const Duration(minutes: 9)),
    ),
    ConversationSummary(
      id: 'd9',
      type: ConversationType.direct,
      title: 'Layla Haddad',
      unreadCount: 3,
      lastMessage: 'Spin class on Thursday?',
      lastMessageAt: now.subtract(const Duration(minutes: 30)),
    ),
  ];

  static List<ConversationSummary> _gymOne(DateTime now) => [
    ConversationSummary(
      id: 'general',
      type: ConversationType.gymChannel,
      title: 'General',
      unreadCount: 2,
      lastMessage: 'Coach Karim: Olympic lifting clinic starts at 18:30',
      lastMessageAt: now.subtract(const Duration(minutes: 4)),
    ),
    ConversationSummary(
      id: 'd1',
      type: ConversationType.direct,
      title: 'Marcus Vance',
      unreadCount: 1,
      lastMessage: 'Ready for heavy pulls tomorrow at 07:00?',
      lastMessageAt: now.subtract(const Duration(minutes: 12)),
    ),
    ConversationSummary(
      id: 'd2',
      type: ConversationType.direct,
      title: 'Nadia Khoury',
      unreadCount: 0,
      lastMessage: 'Here are the hip mobility cues for today',
      lastMessageAt: now.subtract(const Duration(hours: 1)),
    ),
    ConversationSummary(
      id: 'd3',
      type: ConversationType.direct,
      title: 'Sara Al-Mansoor',
      unreadCount: 0,
      lastMessage: 'Track intervals Saturday at 08:00?',
      lastMessageAt: now.subtract(const Duration(hours: 3)),
    ),
  ];

  @override
  Future<List<ConversationSummary>> conversations() async {
    await Future<void>.delayed(latency);
    return List.unmodifiable([
      for (final c in _items) c.copyWith(isMuted: store.muted.contains(c.id)),
    ]);
  }

  @override
  Future<int> unreadCount() async => [
    for (final c in _items)
      if (!store.muted.contains(c.id)) c.unreadCount,
  ].fold<int>(0, (a, b) => a + b);

  @override
  Future<void> markRead(String conversationId) async {
    await Future<void>.delayed(latency);
    _items = [
      for (final c in _items)
        c.id == conversationId ? c.copyWith(unreadCount: 0) : c,
    ];
  }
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
  final _controller = StreamController<void>.broadcast();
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
  Future<ChannelState> load() async {
    await Future<void>.delayed(latency);
    return ChannelState(
      conversationId: 'general',
      messages: List.of(_messages),
      isMuted: store.muted.contains('general'),
      lastReadAt: _messages[1].sentAt,
    );
  }

  @override
  Future<ChannelPage> latest(String conversationId) async =>
      ChannelPage(messages: List.of(_messages));

  @override
  Future<ChannelPage> older(String conversationId, String cursor) async =>
      const ChannelPage(messages: []);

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
    _controller.add(null);
  }

  @override
  Future<void> deleteMessage(String conversationId, String messageId) async {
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
  Stream<void> changes(String conversationId) => _controller.stream;
}
