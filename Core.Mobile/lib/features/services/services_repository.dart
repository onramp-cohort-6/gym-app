import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart'
    show GymDate, GymTime;

/// the withdraw and cancel calls (still stubs, #511). The services are `ServiceCatalogRepository`, the sessions `SessionsRepository`, booking and My bookings `BookingsRepository`.
abstract interface class ServicesRepository {
  /// `POST /bookings/{id}/withdraw`: only while Requested.
  Future<void> withdraw(String bookingId);

  /// `POST /bookings/{id}/cancel`: asks staff to cancel an approved booking.
  Future<void> requestCancel(String bookingId);
}

/// Stands in for the API. Three services: a class that needs approval, a
/// personal training service that needs approval, and a free class that does
/// not. A note of `fail` makes the booking call fail with no connection.
class FakeServicesRepository implements ServicesRepository {
  FakeServicesRepository({
    this.latency = const Duration(milliseconds: 600),
    DateTime? now,
  }) : _now = now ?? DateTime.now();

  final Duration latency;
  final DateTime _now;

  static GymDate _dateOf(DateTime d) => GymDate(d.year, d.month, d.day);
  static GymTime _timeOf(DateTime d) => GymTime(d.hour, d.minute);

  static const _nadia = Coach(
    id: 'c1',
    name: 'Nadia Khoury',
    title: 'Strength and conditioning',
  );
  static const _marcus = Coach(id: 'c2', name: 'Marcus Vance');
  static const _sara = Coach(id: 'c3', name: 'Sara Haddad');

  static const _catalog = [
    (
      id: 's1',
      name: 'HIIT Turf Conditioning',
      kind: ServiceKind.groupClass,
      description: 'High-intensity intervals on sleds, rowers and kettlebells.',
      minutes: 45,
      price: 18.0,
      approval: true,
      space: 'Main Turf Zone',
      coaches: [_nadia, _marcus],
      capacity: 16,
    ),
    (
      id: 's2',
      name: 'Strength Coaching Session',
      kind: ServiceKind.personal,
      description: 'Private barbell technique, programming and pacing review.',
      minutes: 60,
      price: 55.0,
      approval: true,
      space: 'Lifting Floor',
      coaches: [_marcus],
      capacity: 1,
    ),
    (
      id: 's3',
      name: 'Mobility and Yoga Flow',
      kind: ServiceKind.groupClass,
      description: 'Joint range of motion, hip mobility and guided breathwork.',
      minutes: 50,
      price: null,
      approval: false,
      space: 'Studio',
      coaches: [_sara],
      capacity: 12,
    ),
  ];

  late final List<MyBooking> _bookings = _seed();

  /// One booking in each of the eight statuses, so every chip can be seen.
  List<MyBooking> _seed() {
    MyBooking make(
      String id,
      BookingStatus status,
      String name,
      ServiceKind kind,
      String coach,
      Duration offset,
    ) => MyBooking(
      id: id,
      status: status,
      serviceName: name,
      kind: kind,
      coachName: coach,
      date: _dateOf(_now.add(offset)),
      time: _timeOf(_now.add(offset)),
      startsAt: _now.add(offset).toUtc(),
      canWithdraw: status == BookingStatus.requested,
      canCancel: status == BookingStatus.approved,
    );
    return [
      make(
        'b1',
        BookingStatus.approved,
        'Strength Coaching Session',
        ServiceKind.personal,
        'Marcus Vance',
        const Duration(days: 1),
      ),
      make(
        'b2',
        BookingStatus.requested,
        'HIIT Turf Conditioning',
        ServiceKind.groupClass,
        'Nadia Khoury',
        const Duration(hours: 6),
      ),
      make(
        'b3',
        BookingStatus.cancelRequested,
        'Strength Coaching Session',
        ServiceKind.personal,
        'Marcus Vance',
        const Duration(days: 2),
      ),
      make(
        'b4',
        BookingStatus.attended,
        'Mobility and Yoga Flow',
        ServiceKind.groupClass,
        'Sara Haddad',
        const Duration(days: -3),
      ),
      make(
        'b5',
        BookingStatus.rejected,
        'HIIT Turf Conditioning',
        ServiceKind.groupClass,
        'Nadia Khoury',
        const Duration(days: -6),
      ),
      make(
        'b6',
        BookingStatus.cancelled,
        'Strength Coaching Session',
        ServiceKind.personal,
        'Marcus Vance',
        const Duration(days: -9),
      ),
      make(
        'b7',
        BookingStatus.withdrawn,
        'Mobility and Yoga Flow',
        ServiceKind.groupClass,
        'Sara Haddad',
        const Duration(days: -12),
      ),
      make(
        'b8',
        BookingStatus.noShow,
        'HIIT Turf Conditioning',
        ServiceKind.groupClass,
        'Nadia Khoury',
        const Duration(days: -15),
      ),
    ];
  }

  final Map<String, BookingStatus> _booked = {};
  final Map<String, int> _taken = {};

  List<ServiceSession> _generate(int index) {
    final entry = _catalog[index];
    final today = DateTime(_now.year, _now.month, _now.day);
    const hours = [7.0, 12.5, 18.0, 19.5];
    final sessions = <ServiceSession>[];
    for (var day = 0; day < 4; day++) {
      for (var slot = 0; slot < hours.length; slot++) {
        final startsAt = today.add(
          Duration(
            days: day,
            hours: hours[slot].floor(),
            minutes: ((hours[slot] % 1) * 60).round(),
          ),
        );
        if (!startsAt.isAfter(_now)) continue;
        final id = '${entry.id}-$day-$slot';
        // The first slot of each day is full, the others have room.
        final base = entry.capacity == 1
            ? (slot == 0 ? 0 : 1)
            : [0, 6, 2, 5][slot];
        sessions.add(
          ServiceSession(
            id: id,
            date: GymDate(startsAt.year, startsAt.month, startsAt.day),
            time: GymTime(startsAt.hour, startsAt.minute),
            startsAt: startsAt.toUtc(),
            capacity: entry.capacity,
            spotsLeft: (base - (_taken[id] ?? 0)).clamp(0, entry.capacity),
            coach: entry.coaches[(day + slot) % entry.coaches.length],
            spaceName: entry.space,
            myBookingStatus: _booked[id],
          ),
        );
      }
    }
    return sessions;
  }

  Service _build(int index, {bool withNext = true}) {
    final entry = _catalog[index];
    final first = _generate(index).where((s) => s.isBookable).firstOrNull;
    final next = first == null
        ? null
        : NextSession(
            id: first.id,
            startsAt: first.startsAt,
            spotsLeft: first.spotsLeft,
          );
    return Service(
      id: entry.id,
      name: entry.name,
      kind: entry.kind,
      description: entry.description,
      durationMinutes: entry.minutes,
      price: entry.price,
      currency: 'USD',
      requiresApproval: entry.approval,
      coaches: entry.coaches,
      spaceName: entry.space,
      nextSession: withNext ? next : null,
    );
  }

  /// The sample services; the services tests serve them.
  Future<List<Service>> services() async {
    await Future<void>.delayed(latency);
    return [for (var i = 0; i < _catalog.length; i++) _build(i)];
  }

  /// One sample service.
  Future<Service> service(String id) async {
    await Future<void>.delayed(latency);
    final index = _catalog.indexWhere((s) => s.id == id);
    if (index < 0) throw StateError('Service.NotFound');
    return _build(index);
  }

  /// The sample sessions of a service; the session tests serve them.
  Future<List<ServiceSession>> sessions(String serviceId) async {
    await Future<void>.delayed(latency);
    final index = _catalog.indexWhere((s) => s.id == serviceId);
    if (index < 0) throw StateError('Service.NotFound');
    return _generate(index);
  }

  /// The sample booking call; the booking tests serve it.
  Future<BookingCreated> book(String sessionId, {String? note}) async {
    await Future<void>.delayed(latency);
    if (note == 'fail') throw const BookingException(BookingFailure.network);
    final serviceId = sessionId.split('-').first;
    final index = _catalog.indexWhere((s) => s.id == serviceId);
    final session = index < 0
        ? null
        : _generate(index).where((s) => s.id == sessionId).firstOrNull;
    if (session == null) {
      throw const BookingException(BookingFailure.notBookable);
    }
    if (session.isBooked) {
      throw const BookingException(BookingFailure.alreadyBooked);
    }
    if (session.isFull) {
      throw const BookingException(BookingFailure.sessionFull);
    }
    final entry = _catalog[index];
    final status = entry.approval
        ? BookingStatus.requested
        : BookingStatus.approved;
    _booked[sessionId] = status;
    _taken[sessionId] = (_taken[sessionId] ?? 0) + 1;
    _bookings.insert(
      0,
      MyBooking(
        id: 'b-$sessionId',
        status: status,
        serviceName: entry.name,
        kind: entry.kind,
        coachName: session.coach?.name,
        spaceName: entry.space,
        date: session.date,
        time: session.time,
        startsAt: session.startsAt,
        note: note,
        canWithdraw: status == BookingStatus.requested,
        canCancel: status == BookingStatus.approved,
      ),
    );
    return BookingCreated(
      id: 'b-$sessionId',
      status: status,
      serviceName: entry.name,
      date: session.date,
      time: session.time,
    );
  }

  /// The sample bookings of a view; the booking tests serve them.
  Future<List<MyBooking>> myBookings(MyBookingView view) async {
    await Future<void>.delayed(latency);
    bool inView(MyBooking b) => switch (view) {
      MyBookingView.upcoming =>
        b.status == BookingStatus.approved && b.startsAt.isAfter(_now),
      MyBookingView.pending =>
        b.status == BookingStatus.requested ||
            b.status == BookingStatus.cancelRequested,
      MyBookingView.history =>
        b.status != BookingStatus.requested &&
            b.status != BookingStatus.cancelRequested &&
            !(b.status == BookingStatus.approved && b.startsAt.isAfter(_now)),
    };
    final list = _bookings.where(inView).toList()
      ..sort(
        (a, b) => view == MyBookingView.history
            ? b.startsAt.compareTo(a.startsAt)
            : a.startsAt.compareTo(b.startsAt),
      );
    return list;
  }

  MyBooking _find(String id) {
    final i = _bookings.indexWhere((b) => b.id == id);
    if (i < 0) {
      throw const BookingActionException(BookingActionFailure.notAllowed);
    }
    return _bookings[i];
  }

  void _set(MyBooking booking, BookingStatus status) {
    _bookings[_bookings.indexOf(booking)] = booking.withStatus(status);
  }

  @override
  Future<void> withdraw(String bookingId) async {
    await Future<void>.delayed(latency);
    final booking = _find(bookingId);
    if (!booking.canWithdraw) {
      throw const BookingActionException(BookingActionFailure.notAllowed);
    }
    _set(booking, BookingStatus.withdrawn);
  }

  @override
  Future<void> requestCancel(String bookingId) async {
    await Future<void>.delayed(latency);
    final booking = _find(bookingId);
    if (!booking.canCancel) {
      throw const BookingActionException(BookingActionFailure.notAllowed);
    }
    _set(booking, BookingStatus.cancelRequested);
  }
}
