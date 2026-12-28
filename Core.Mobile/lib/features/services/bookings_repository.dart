import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart' as api;

/// `POST /bookings`, `GET /me/bookings`, withdraw and cancel. The app uses [RealBookingsRepository]; the fake lives in the tests.
abstract interface class BookingsRepository {
  /// Books a session. [idempotencyKey] is made once per tap on Book and sent again when that same request is
  /// retried, so the API books at most once. Throws [BookingException].
  Future<BookingCreated> book(
    String sessionId, {
    String? note,
    required String idempotencyKey,
  });

  /// One page of the member's bookings in [view]; pass the previous page's cursor for the next one.
  Future<BookingPage> myBookings(MyBookingView view, {String? cursor});

  /// `POST /bookings/{id}/withdraw`: only while Requested. Throws [BookingActionException].
  Future<void> withdraw(String bookingId);

  /// `POST /bookings/{id}/cancel`: cancels at once outside the cancel window, otherwise asks staff. Throws
  /// [BookingActionException].
  Future<CancelOutcome> requestCancel(String bookingId);
}

class RealBookingsRepository implements BookingsRepository {
  RealBookingsRepository(this._api);

  final api.BookingsApi _api;

  @override
  Future<BookingCreated> book(
    String sessionId, {
    String? note,
    required String idempotencyKey,
  }) async {
    try {
      final created = await _api.book(
        sessionId: sessionId,
        note: note,
        idempotencyKey: idempotencyKey,
      );
      return BookingCreated(
        id: created.id,
        status: _status(created.status),
        serviceName: created.session.serviceName,
        date: created.session.gymDate,
        time: created.session.gymStartTime,
      );
    } on api.ApiException catch (error) {
      throw BookingException(_failure(error));
    }
  }

  @override
  Future<BookingPage> myBookings(MyBookingView view, {String? cursor}) async {
    final page = await _api.myBookings(view: _view(view), cursor: cursor);
    return BookingPage(
      items: [for (final row in page.items) _booking(row)],
      nextCursor: page.nextCursor,
    );
  }

  @override
  Future<void> withdraw(String bookingId) async {
    try {
      await _api.withdraw(bookingId);
    } on api.ApiException catch (error) {
      throw BookingActionException(_actionFailure(error));
    }
  }

  @override
  Future<CancelOutcome> requestCancel(String bookingId) async {
    try {
      final state = await _api.requestCancel(bookingId);
      return _status(state.status) == BookingStatus.cancelled
          ? CancelOutcome.cancelled
          : CancelOutcome.cancelRequested;
    } on api.ApiException catch (error) {
      throw BookingActionException(_actionFailure(error));
    }
  }

  BookingActionFailure _actionFailure(api.ApiException error) =>
      error.kind == api.ApiFailureKind.network
      ? BookingActionFailure.network
      : BookingActionFailure.notAllowed;

  MyBooking _booking(api.MyBookingDto row) => MyBooking(
    id: row.id,
    status: _status(row.status),
    serviceName: row.serviceName,
    kind: row.kind == api.ServiceKind.personal
        ? ServiceKind.personal
        : ServiceKind.groupClass,
    coachName: row.coachName,
    spaceName: row.spaceName,
    date: row.gymDate,
    time: row.gymStartTime,
    startsAt: row.startsAtUtc,
    note: row.note,
    canWithdraw: row.canWithdraw,
    canCancel: row.canCancel,
  );

  api.MyBookingView _view(MyBookingView view) => switch (view) {
    MyBookingView.upcoming => api.MyBookingView.upcoming,
    MyBookingView.pending => api.MyBookingView.pending,
    MyBookingView.history => api.MyBookingView.history,
  };

  /// A status this app does not know gets a neutral label. What the member may do comes from the server's flags.
  BookingStatus _status(api.BookingStatus status) => switch (status) {
    api.BookingStatusKnown(:final value) => switch (value) {
      api.BookingStatusValue.requested => BookingStatus.requested,
      api.BookingStatusValue.approved => BookingStatus.approved,
      api.BookingStatusValue.rejected => BookingStatus.rejected,
      api.BookingStatusValue.withdrawn => BookingStatus.withdrawn,
      api.BookingStatusValue.cancelRequested => BookingStatus.cancelRequested,
      api.BookingStatusValue.cancelled => BookingStatus.cancelled,
      api.BookingStatusValue.attended => BookingStatus.attended,
      api.BookingStatusValue.noShow => BookingStatus.noShow,
    },
    api.BookingStatusUnknown() => BookingStatus.unknown,
  };

  BookingFailure _failure(api.ApiException error) {
    if (error.kind == api.ApiFailureKind.network) return BookingFailure.network;
    return switch (error.code) {
      'Booking.SessionFull' => BookingFailure.sessionFull,
      'Booking.AlreadyBooked' => BookingFailure.alreadyBooked,
      'Session.NotBookable' || 'Session.NotFound' => BookingFailure.notBookable,
      'Booking.NotAllowed' => BookingFailure.notAllowed,
      'Idempotency.InProgress' => BookingFailure.inProgress,
      _ => BookingFailure.other,
    };
  }
}
