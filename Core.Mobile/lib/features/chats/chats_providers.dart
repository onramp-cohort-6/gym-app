import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_repository.dart';

final chatsRepositoryProvider = Provider<ChatsRepository>(
  // No delay: the tab badge loads this at app start, on every screen.
  (ref) => FakeChatsRepository(latency: Duration.zero),
);

/// The member's conversations. Read again after a conversation is opened.
final conversationsProvider =
    FutureProvider.autoDispose<List<ConversationSummary>>(
      (ref) => ref.watch(chatsRepositoryProvider).conversations(),
    );

/// Unread messages in all conversations, for the badge on the Chats tab.
/// Muted conversations do not count. 0 while the list is loading or failed.
final totalUnreadProvider = Provider.autoDispose<int>((ref) {
  final list = ref.watch(conversationsProvider).value ?? const [];
  return list.fold(0, (sum, c) => c.isMuted ? sum : sum + c.unreadCount);
});

final chatFilterProvider =
    NotifierProvider.autoDispose<ChatFilterNotifier, ChatFilter>(
      ChatFilterNotifier.new,
    );

class ChatFilterNotifier extends Notifier<ChatFilter> {
  @override
  ChatFilter build() => ChatFilter.all;

  void select(ChatFilter filter) => state = filter;
}

/// Marks a conversation read and refreshes the list. Never throws: a failed
/// call only leaves the badge until the next refresh.
Future<void> markConversationRead(WidgetRef ref, String conversationId) async {
  try {
    await ref.read(chatsRepositoryProvider).markRead(conversationId);
  } on Object {
    // The unread count stays; the next load shows the truth.
  } finally {
    ref.invalidate(conversationsProvider);
  }
}
