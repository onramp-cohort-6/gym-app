/// `experienceLevel` of the contract.
enum CoachExperience { beginner, intermediate, advanced }

/// The goals the form offers. The contract's `goal` is free text, so each one
/// carries the English [value] that is sent.
enum CoachGoal {
  buildStrength('Build strength'),
  improveFitness('Improve fitness'),
  improveMobility('Improve mobility');

  const CoachGoal(this.value);

  final String value;
}

/// One `preferredTimes` entry: a weekday (`DateTime.monday` is 1) and
/// gym-local `HH:mm` times.
typedef CoachTimeSlot = ({int day, String from, String to});

/// What the form starts from, read from the member's gym profile.
typedef CoachProfile = ({
  CoachExperience? experience,
  List<CoachTimeSlot> preferredTimes,
});

/// The body of `POST /coach/plans`.
class CoachPlanRequest {
  const CoachPlanRequest({
    required this.goal,
    required this.experience,
    required this.preferredTimes,
    this.notes,
  });

  final CoachGoal goal;
  final CoachExperience experience;
  final List<CoachTimeSlot> preferredTimes;
  final String? notes;
}

/// `CoachPlans.Status`.
enum CoachPlanStatus { draft, accepted, declined }

class CoachPlan {
  const CoachPlan({
    required this.id,
    required this.status,
    required this.goal,
    required this.summary,
    required this.disclaimer,
    required this.items,
    required this.currency,
  });

  final String id;
  final CoachPlanStatus status;
  final String goal;
  final String summary;

  /// Health disclaimer written by the server. Always shown with the plan.
  final String disclaimer;
  final List<CoachPlanItem> items;

  /// The gym's currency code (`Workspace.Currency`), for the item prices.
  final String currency;

  CoachPlan withStatus(CoachPlanStatus status) => CoachPlan(
    id: id,
    status: status,
    goal: goal,
    summary: summary,
    disclaimer: disclaimer,
    items: items,
    currency: currency,
  );
}

/// One line of a plan. With no [sessionId] it is general advice and there is
/// nothing to book.
class CoachPlanItem {
  const CoachPlanItem({
    required this.id,
    required this.title,
    required this.note,
    this.serviceId,
    this.sessionId,
    this.startsAt,
    this.coachName,
    this.price,
    this.requiresApproval = false,
  });

  final String id;
  final String title;
  final String note;
  final String? serviceId;
  final String? sessionId;
  final DateTime? startsAt;
  final String? coachName;

  /// Informational, in the gym's currency. Null means included.
  final double? price;
  final bool requiresApproval;

  bool get isBookable => sessionId != null;
}

/// The answer for one item of `POST /coach/plans/{id}/bookings`: either a
/// booking with its status, or the code of why it was not made.
class CoachBookingResult {
  const CoachBookingResult({
    required this.itemId,
    this.bookingId,
    this.status,
    this.errorCode,
  });

  final String itemId;
  final String? bookingId;
  final CoachBookingStatus? status;
  final String? errorCode;

  bool get isBooked => errorCode == null;
}

/// A new booking is Requested, or Approved at once when the service needs no
/// approval.
enum CoachBookingStatus { requested, approved }

/// Why a coach call failed: the contract's error codes, or no answer.
enum CoachFailure {
  noMatchingSessions,
  planNotFound,
  planNotDraft,
  planNotAccepted,
  offline,
}

class CoachException implements Exception {
  const CoachException(this.failure);

  final CoachFailure failure;
}
