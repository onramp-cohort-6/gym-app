import 'package:gymhive/features/chats/chats_models.dart';

/// The calls the Chats tab needs. There is no chat endpoint in the S0.1 stubs
/// yet; the shapes follow module 8 of the ER v4.2.
abstract interface class ChatsRepository {
  Future<List<ConversationSummary>> conversations();

  /// Sets `LastReadAt` to now, so the unread count drops to 0.
  Future<void> markRead(String conversationId);
}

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
  Future<void> markRead(String conversationId) async {
    await Future<void>.delayed(latency);
    _items = [
      for (final c in _items)
        c.id == conversationId ? c.copyWith(unreadCount: 0) : c,
    ];
  }
}
