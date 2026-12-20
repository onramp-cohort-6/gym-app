/// Who wrote a message (`AssistantMessages.Role`).
enum AssistantRole { user, assistant, staff }

/// A gym document an answer is based on (`AssistantCitations` and its chunk).
/// [rank] is the number shown in the answer as [1], [2] and so on.
class Citation {
  const Citation({
    required this.rank,
    required this.title,
    required this.kind,
    required this.excerpt,
  });

  final int rank;
  final String title;

  /// The document kind the gym gave it, for example FAQ or Policy.
  final String kind;
  final String excerpt;
}

/// One message of an assistant conversation.
class AssistantMessage {
  const AssistantMessage({
    required this.id,
    required this.role,
    required this.content,
    required this.createdAt,
    this.citations = const [],
    this.isLowConfidence = false,
  });

  final String id;
  final AssistantRole role;

  /// Answers mark their sources with [1], [2] in the text.
  final String content;
  final DateTime createdAt;
  final List<Citation> citations;

  /// The assistant could not find a reliable answer in the gym's documents.
  /// The member can send the question to staff.
  final bool isLowConfidence;
}

class AssistantConversation {
  const AssistantConversation({required this.id, required this.messages});

  final String id;
  final List<AssistantMessage> messages;
}

/// Longest question the app sends.
const questionMaxLength = 500;

/// Questions offered on an empty chat. Words only; the gym's own answers come
/// from its documents.
const suggestedQuestionKeys = ['hours', 'points', 'cancellation', 'training'];

/// `EscalationRequests.Status`.
enum EscalationStatus { open, answered, closed }

/// A question forwarded to the gym's staff. The AI draft the API keeps for
/// staff is never part of this model.
class Escalation {
  const Escalation({
    required this.status,
    required this.question,
    this.staffName,
    this.reply,
    this.answeredAt,
  });

  final EscalationStatus status;
  final String question;
  final String? staffName;
  final String? reply;
  final DateTime? answeredAt;
}
