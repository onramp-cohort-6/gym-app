import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/paging.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_dates.dart'
    show GymDate, GymTime;
export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/core/idempotency.dart'
    show newIdempotencyKey;
export 'package:gymhive/infrastructure/api/core/paging.dart'
    show CursorPage, OffsetPage;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        BookingCreatedDto,
        BookingDecisionDto,
        BookingSessionSummaryDto,
        BookingStateDto,
        BookingStatus,
        BookingStatusKnown,
        BookingStatusUnknown,
        BookingStatusValue,
        CoachRef,
        MemberRef,
        MyBookingDto,
        MyBookingView,
        MyBookingViewKnown,
        MyBookingViewUnknown,
        MyBookingViewValue,
        NextSessionDto,
        ServiceDto,
        ServiceKind,
        ServiceKindKnown,
        ServiceKindUnknown,
        ServiceKindValue,
        ServiceListItemDto,
        ServiceSessionDto,
        SessionStatus,
        SessionStatusKnown,
        SessionStatusUnknown,
        SessionStatusValue,
        StaffBookingDto;

/// Services and bookings (M3): the catalogue, sessions, booking and the member's own bookings, plus the booking
/// approvals staff with `bookings.manage` decide. Every method throws [ApiException] on failure. Service, session,
/// space and coach management is the dashboard's.
///
/// Serves `ServicesRepository` (services, service detail, sessions, book, my bookings, withdraw, request
/// cancellation) and the "booking approvals" shortcut of #84.
class BookingsApi {
  BookingsApi(this._client);

  final M3ServicesAndBookingClient _client;

  /// The gym's services, optionally of one kind or with a session on [date].
  Future<CursorPage<ServiceListItemDto>> services({
    ServiceKind? kind,
    GymDate? date,
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.servicesGetServices(
        kind: kind,
        date: date?.toWire(),
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });

  Future<ServiceDto> service(String serviceId) => guard(
    () async => requirePayload(
      (await _client.servicesGetService(id: serviceId)).payload,
    ),
  );

  /// The service's sessions from [from] to [to] (gym-local days, at most 31 days, not paged).
  Future<List<ServiceSessionDto>> sessions(
    String serviceId, {
    required GymDate from,
    required GymDate to,
    String? coachUserId,
  }) => guard(
    () async => requirePayload(
      (await _client.servicesGetSessions(
        id: serviceId,
        from: from.toWire(),
        to: to.toWire(),
        coachUserId: coachUserId,
      )).payload,
    ).items,
  );

  /// Books a session: Requested, or Approved at once when the service needs no approval. Make [idempotencyKey]
  /// with [newIdempotencyKey] once per tap and pass it again when retrying, so a retry never books twice.
  Future<BookingCreatedDto> book({
    required String sessionId,
    String? note,
    required String idempotencyKey,
  }) => guard(
    () async => requirePayload(
      (await _client.bookingsCreate(
        idempotencyKey: idempotencyKey,
        body: CreateBookingRequest(sessionId: sessionId, note: note),
      )).payload,
    ),
  );

  /// The member's own bookings: upcoming, pending or history.
  Future<CursorPage<MyBookingDto>> myBookings({
    MyBookingView? view,
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.myBookingsGetMyBookings(
        view: view,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });

  /// Withdraws a booking that is still Requested.
  Future<BookingStateDto> withdraw(String bookingId) => guard(
    () async =>
        requirePayload((await _client.bookingsWithdraw(id: bookingId)).payload),
  );

  /// Cancels the member's booking: Cancelled outside the cancel window, otherwise CancelRequested for staff.
  Future<BookingStateDto> requestCancel(String bookingId) => guard(
    () async =>
        requirePayload((await _client.bookingsCancel(id: bookingId)).payload),
  );

  /// Staff with `bookings.manage`: the gym's bookings, for example the ones waiting for approval
  /// ([BookingStatus.requested]).
  Future<OffsetPage<StaffBookingDto>> staffBookings({
    BookingStatus? status,
    GymDate? from,
    GymDate? to,
    String? serviceId,
    String? sessionId,
    String? userId,
    String? search,
    int? page,
    int? pageSize,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.bookingsGetBookings(
        status: status,
        from: from?.toWire(),
        to: to?.toWire(),
        serviceId: serviceId,
        sessionId: sessionId,
        userId: userId,
        search: search,
        page: page,
        pageSize: pageSize,
      )).payload,
    );
    return OffsetPage(
      items: result.items,
      page: result.page,
      pageSize: result.pageSize,
      totalCount: result.totalCount,
      totalPages: result.totalPages,
    );
  });

  /// Staff with `bookings.manage`: approve, reject or cancel a booking, or mark it Attended or NoShow.
  Future<BookingDecisionDto> setStatus(
    String bookingId,
    BookingStatus status, {
    String? note,
  }) => guard(
    () async => requirePayload(
      (await _client.bookingsSetStatus(
        id: bookingId,
        body: SetBookingStatusRequest(status: status, note: note),
      )).payload,
    ),
  );
}

final bookingsApiProvider = Provider<BookingsApi>(
  (ref) => BookingsApi(ref.watch(gymApiProvider).m3ServicesAndBooking),
);

/// When the next session starts, as a UTC [DateTime].
extension NextSessionDates on NextSessionDto {
  DateTime get startsAtUtc => parseApiTimestamp(startsAt);

  GymDate? get gymDate => switch (localDate) {
    final date? => GymDate.parse(date),
    null => null,
  };

  GymTime? get gymStartTime => switch (localStartTime) {
    final time? => GymTime.parse(time),
    null => null,
  };
}

/// The session's times: UTC instants, and the gym-local day and start time.
extension ServiceSessionDates on ServiceSessionDto {
  DateTime get startsAtUtc => parseApiTimestamp(startsAt);

  DateTime get endsAtUtc => parseApiTimestamp(endsAt);

  GymDate get gymDate => GymDate.parse(localDate);

  GymTime get gymStartTime => GymTime.parse(localStartTime);
}

/// The booked session's start: a UTC instant, and the gym-local day and time.
extension BookingSessionSummaryDates on BookingSessionSummaryDto {
  DateTime get startsAtUtc => parseApiTimestamp(startsAt);

  GymDate get gymDate => GymDate.parse(localDate);

  GymTime get gymStartTime => GymTime.parse(localStartTime);
}

/// The booking's start: a UTC instant, and the gym-local day and time.
extension MyBookingDates on MyBookingDto {
  DateTime get startsAtUtc => parseApiTimestamp(startsAt);

  GymDate get gymDate => GymDate.parse(localDate);

  GymTime get gymStartTime => GymTime.parse(localStartTime);
}

/// The booking's start and the staff decision time.
extension StaffBookingDates on StaffBookingDto {
  DateTime get startsAtUtc => parseApiTimestamp(startsAt);

  GymDate get gymDate => GymDate.parse(localDate);

  GymTime get gymStartTime => GymTime.parse(localStartTime);

  DateTime? get decidedAtUtc => parseApiTimestampOrNull(decidedAt);
}

/// When staff decided, as a UTC [DateTime].
extension BookingDecisionDates on BookingDecisionDto {
  DateTime? get decidedAtUtc => parseApiTimestampOrNull(decidedAt);
}
