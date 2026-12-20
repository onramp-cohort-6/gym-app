import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/assistant/assistant_models.dart';
import 'package:gymhive/features/assistant/assistant_repository.dart';

final assistantRepositoryProvider = Provider<AssistantRepository>(
  // No delay in the fake: screens that open it must not leave timers behind.
  (ref) => FakeAssistantRepository(latency: Duration.zero),
);

/// A saved conversation, for the sources page.
final assistantConversationProvider = FutureProvider.autoDispose
    .family<AssistantConversation, String>(
      (ref, id) => ref.watch(assistantRepositoryProvider).conversation(id),
    );

class AssistantChatState {
  const AssistantChatState({
    this.conversationId,
    this.messages = const [],
    this.isAsking = false,
    this.failedQuestion,
  });

  final String? conversationId;
  final List<AssistantMessage> messages;

  /// Waiting for an answer ("Checking documents...").
  final bool isAsking;

  /// The question that did not get an answer, for Retry.
  final String? failedQuestion;
}

final assistantChatProvider = NotifierProvider.autoDispose
    .family<AssistantChatNotifier, AssistantChatState, String?>(
      AssistantChatNotifier.new,
    );

class AssistantChatNotifier extends Notifier<AssistantChatState> {
  AssistantChatNotifier(this.initialId);

  final String? initialId;

  @override
  AssistantChatState build() {
    if (initialId != null) _load(initialId!);
    return AssistantChatState(
      conversationId: initialId,
      isAsking: initialId != null,
    );
  }

  Future<void> _load(String id) async {
    try {
      final c = await ref.read(assistantRepositoryProvider).conversation(id);
      state = AssistantChatState(conversationId: c.id, messages: c.messages);
    } on Object {
      state = AssistantChatState(conversationId: id);
    }
  }

  Future<void> ask(String text) async {
    final question = text.trim();
    if (question.isEmpty ||
        question.length > questionMaxLength ||
        state.isAsking) {
      return;
    }
    // The question shows at once; it is replaced by the saved messages.
    final shown = [
      ...state.messages,
      AssistantMessage(
        id: 'pending',
        role: AssistantRole.user,
        content: question,
        createdAt: DateTime.now(),
      ),
    ];
    state = AssistantChatState(
      conversationId: state.conversationId,
      messages: shown,
      isAsking: true,
    );
    try {
      final c = await ref
          .read(assistantRepositoryProvider)
          .ask(conversationId: state.conversationId, question: question);
      state = AssistantChatState(conversationId: c.id, messages: c.messages);
    } on Object {
      state = AssistantChatState(
        conversationId: state.conversationId,
        messages: state.messages.sublist(0, state.messages.length - 1),
        failedQuestion: question,
      );
    }
  }

  Future<void> retry() async {
    final question = state.failedQuestion;
    if (question != null) await ask(question);
  }
}

/// The request sent from a conversation. Invalidate it to check for a reply.
final escalationProvider = FutureProvider.autoDispose
    .family<Escalation?, String>(
      (ref, id) => ref.watch(assistantRepositoryProvider).escalation(id),
    );

/// The question that would be sent: the last one the member asked.
final escalationQuestionProvider = FutureProvider.autoDispose
    .family<String, String>((ref, id) async {
      final c = await ref.watch(assistantRepositoryProvider).conversation(id);
      return c.messages.lastWhere((m) => m.role == AssistantRole.user).content;
    });

/// True when the question was sent to staff.
Future<bool> sendToStaff(WidgetRef ref, String conversationId) async {
  try {
    await ref.read(assistantRepositoryProvider).escalate(conversationId);
    return true;
  } on Object {
    return false;
  } finally {
    ref.invalidate(escalationProvider(conversationId));
  }
}
