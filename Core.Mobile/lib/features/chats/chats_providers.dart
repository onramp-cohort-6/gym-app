import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_real_repositories.dart';
import 'package:gymhive/features/chats/chats_repository.dart';
import 'package:gymhive/infrastructure/api/chat_api.dart' show chatApiProvider;
import 'package:gymhive/infrastructure/api/realtime_api.dart';

/// The chats of the active gym. The API reads the session gym; a gym switch
/// rebuilds the list (see [conversationsProvider]).
final chatsRepositoryProvider = Provider<ChatsRepository>(
  (ref) => RealChatsRepository(ref.watch(chatApiProvider)),
);

const _changesTheList = {
  RealtimeEventType.messageCreated,
  RealtimeEventType.messageDeleted,
  RealtimeEventType.conversationRead,
  RealtimeEventType.refresh,
};

/// The member's conversations in the active gym. Read again after a
/// conversation is opened, when a live event says a chat changed and after a gym
/// switch, which drops the list of the gym that was left.
final conversationsProvider =
    FutureProvider.autoDispose<List<ConversationSummary>>((ref) {
      ref.watch(activeGymIdProvider);
      // With chat off for the gym nothing is asked.
      final switches = ref.watch(featureSwitchesProvider);
      if (!switches.isEnabled(FeatureKeys.chat)) return const [];
      final live = ref.watch(realtimeClientProvider).events.listen((event) {
        if (_changesTheList.contains(event.type)) ref.invalidateSelf();
      });
      ref.onDispose(live.cancel);
      return ref.watch(chatsRepositoryProvider).conversations();
    }, retry: (_, _) => null);

/// The badge number from `GET /conversations/unread-count`. It is read after
/// the list, so every reload of the list (a send, a mute, a read) refreshes it.
/// 0 while loading or when it failed.
final totalUnreadProvider = Provider.autoDispose<int>(
  (ref) => ref.watch(_unreadCountProvider).value ?? 0,
);

final _unreadCountProvider = FutureProvider.autoDispose<int>((ref) async {
  final list = await ref.watch(conversationsProvider.future);
  // Chat off for the gym: the list is empty and nothing more is asked.
  if (list.isEmpty) return 0;
  return ref.watch(chatsRepositoryProvider).unreadCount();
}, retry: (_, _) => null);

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
