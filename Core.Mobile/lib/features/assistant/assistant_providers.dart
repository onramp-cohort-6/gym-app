import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/assistant/assistant_models.dart';
import 'package:gymhive/features/assistant/assistant_repository.dart';

/// Whether the assistant has a data source. There is no real one yet (#517), so
/// a release build shows coming soon and sends nothing.
final assistantAvailableProvider = Provider<bool>((ref) => kDebugMode);

/// The assistant answers from the active gym's documents: a gym switch gets a
/// new repository, so the conversations of the gym that was left are dropped.
final assistantRepositoryProvider = Provider<AssistantRepository>((ref) {
  ref.watch(activeGymIdProvider);
  if (!ref.watch(assistantAvailableProvider)) {
    throw StateError('No assistant data source.');
  }
  // No delay in the fake: screens that open it must not leave timers behind.
  return FakeAssistantRepository(latency: Duration.zero);
});

/// A saved conversation, for the sources page.
final assistantConversationProvider = FutureProvider.autoDispose
    .family<AssistantConversation, String>((ref, id) {
      ref.watch(activeGymIdProvider);
      return ref.watch(assistantRepositoryProvider).conversation(id);
    });

class AssistantChatState {
  const AssistantChatState({
    this.conversationId,
    this.messages = const [],
    this.isAsking = false,
    this.failedQuestion,
    this.failure,
  });

  final String? conversationId;
  final List<AssistantMessage> messages;

  /// Waiting for an answer ("Checking documents...").
  final bool isAsking;

  /// The question that did not get an answer, for Retry.
  final String? failedQuestion;

  /// Why [failedQuestion] got no answer.
  final AssistantFailure? failure;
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
    // A gym switch starts the chat again: it belongs to one gym.
    ref.watch(activeGymIdProvider);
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
    } on Object catch (error) {
      state = AssistantChatState(
        conversationId: state.conversationId,
        messages: state.messages.sublist(0, state.messages.length - 1),
        failedQuestion: question,
        failure: error is AssistantException
            ? error.failure
            : AssistantFailure.offline,
      );
    }
  }

  Future<void> retry() async {
    final question = state.failedQuestion;
    if (question != null) await ask(question);
  }
}

/// What a staff request is about: the conversation and the member's question
/// (`messageId` of the contract) the tapped answer replies to.
typedef EscalationTarget = ({String conversationId, String messageId});

/// The request sent for one question. Invalidate it to check for a reply.
final escalationProvider = FutureProvider.autoDispose
    .family<Escalation?, EscalationTarget>(
      (ref, target) => ref
          .watch(assistantRepositoryProvider)
          .escalation(target.conversationId, messageId: target.messageId),
    );

/// The question that would be sent.
final escalationQuestionProvider = FutureProvider.autoDispose
    .family<String, EscalationTarget>((ref, target) async {
      final c = await ref
          .watch(assistantRepositoryProvider)
          .conversation(target.conversationId);
      return c.messages
          .firstWhere(
            (m) => m.id == target.messageId && m.role == AssistantRole.user,
          )
          .content;
    });

/// True when the question was sent to staff.
Future<bool> sendToStaff(WidgetRef ref, EscalationTarget target) async {
  try {
    await ref
        .read(assistantRepositoryProvider)
        .escalate(target.conversationId, messageId: target.messageId);
    return true;
  } on Object {
    return false;
  } finally {
    ref.invalidate(escalationProvider(target));
  }
}
