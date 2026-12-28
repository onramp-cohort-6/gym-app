import 'package:gymhive/infrastructure/api/bookings_api.dart'
    show GymDate, GymTime;

/// A group class or a one-to-one session (stub `ServiceKind`).
enum ServiceKind { groupClass, personal }

/// The eight booking statuses of the API (stub `BookingStatus`), and [unknown] for one a newer server sends.
enum BookingStatus {
  requested,
  approved,
  rejected,
  withdrawn,
  cancelRequested,
  cancelled,
  attended,
  noShow,
  unknown,
}

class Coach {
  const Coach({required this.id, required this.name, this.title});

  final String id;
  final String name;
  final String? title;
}

/// What the services list and the detail page show (stub `ServiceDto`).
/// [price] is informational: it is paid at the club, never in the app. Null
/// means the service is included in the membership.
class Service {
  const Service({
    required this.id,
    required this.name,
    required this.kind,
    required this.durationMinutes,
    required this.requiresApproval,
    this.currency,
    this.description,
    this.price,
    this.coaches = const [],
    this.spaceName,
    this.nextSession,
  });

  final String id;
  final String name;
  final ServiceKind kind;
  final String? description;
  final int durationMinutes;
  final double? price;

  /// The gym's currency code (`Workspace.Currency`); null while the app cannot read it, then the price shows as a
  /// plain number.
  final String? currency;
  final bool requiresApproval;
  final List<Coach> coaches;
  final String? spaceName;
  final NextSession? nextSession;
}

/// The next session of a service on the list (`NextSessionDto`). [date] and [time] are the gym's wall clock and are
/// shown as they are; both are null only for a gym without a time zone, then [startsAt] (UTC) is shown in the phone's.
class NextSession {
  const NextSession({
    required this.id,
    required this.startsAt,
    required this.spotsLeft,
    this.date,
    this.time,
  });

  final String id;
  final DateTime startsAt;
  final GymDate? date;
  final GymTime? time;
  final int spotsLeft;
}

/// One page of services and the cursor of the next one (null on the last).
class ServicePage {
  const ServicePage({required this.items, this.nextCursor});

  final List<Service> items;
  final String? nextCursor;
}

/// One bookable occurrence of a service (`ServiceSessionDto`). [date] and [time] are the gym's wall clock: they are
/// shown as they are and never become a [DateTime]. [startsAt] is the real start (UTC), only for ordering and for
/// telling that a session has started.
class ServiceSession {
  const ServiceSession({
    required this.id,
    required this.date,
    required this.time,
    required this.startsAt,
    required this.capacity,
    required this.spotsLeft,
    this.coach,
    this.spaceName,
    this.myBookingStatus,
  });

  final String id;
  final GymDate date;
  final GymTime time;
  final DateTime startsAt;
  final int capacity;
  final int spotsLeft;
  final Coach? coach;
  final String? spaceName;

  /// Set when the member already has an open booking for this session.
  final BookingStatus? myBookingStatus;

  bool get isFull => spotsLeft <= 0;
  bool get isBooked => myBookingStatus != null;
  bool get isBookable => !isFull && !isBooked;
}

/// The answer to a booking request (stub `BookingCreatedDto`).
class BookingCreated {
  const BookingCreated({
    required this.id,
    required this.status,
    required this.serviceName,
    required this.date,
    required this.time,
  });

  final String id;
  final BookingStatus status;
  final String serviceName;

  /// The gym's wall clock, shown as it is.
  final GymDate date;
  final GymTime time;
}

enum BookingFailure {
  sessionFull,
  alreadyBooked,
  notBookable,
  notAllowed,
  inProgress,
  network,
  other,
}

class BookingException implements Exception {
  const BookingException(this.failure);
  final BookingFailure failure;
}

/// One page of the member's bookings and the cursor of the next one (null on the last).
class BookingPage {
  const BookingPage({required this.items, this.nextCursor});

  final List<MyBooking> items;
  final String? nextCursor;
}

/// The three lists on My bookings (stub `MyBookingView`).
enum MyBookingView { upcoming, pending, history }

/// One of the member's bookings (stub `MyBookingDto`). The two flags come
/// from the API: withdraw is allowed only while Requested, a cancellation
/// request only after approval.
class MyBooking {
  const MyBooking({
    required this.id,
    required this.status,
    required this.serviceName,
    required this.kind,
    required this.date,
    required this.time,
    required this.startsAt,
    required this.canWithdraw,
    required this.canCancel,
    this.coachName,
    this.spaceName,
    this.note,
  });

  final String id;
  final BookingStatus status;
  final String serviceName;
  final ServiceKind kind;
  final String? coachName;
  final String? spaceName;

  /// The gym's wall clock, shown as it is. [startsAt] is the real start (UTC), only for ordering.
  final GymDate date;
  final GymTime time;
  final DateTime startsAt;
  final String? note;
  final bool canWithdraw;
  final bool canCancel;

  MyBooking withStatus(BookingStatus next) => MyBooking(
    id: id,
    status: next,
    serviceName: serviceName,
    kind: kind,
    date: date,
    time: time,
    startsAt: startsAt,
    coachName: coachName,
    spaceName: spaceName,
    note: note,
    canWithdraw: next == BookingStatus.requested,
    canCancel: next == BookingStatus.approved,
  );
}

/// What a cancel did: outside the cancel window the booking is cancelled at once, inside it staff must decide.
enum CancelOutcome { cancelled, cancelRequested }

enum BookingActionFailure { notAllowed, network }

class BookingActionException implements Exception {
  const BookingActionException(this.failure);
  final BookingActionFailure failure;
}
