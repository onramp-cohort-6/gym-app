import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart' as api;

/// `GET /services/{id}/sessions`. The app uses [RealSessionsRepository]; the fake lives in the tests.
abstract interface class SessionsRepository {
  /// The service's bookable sessions for the next [RealSessionsRepository.days] days, soonest first. Throws
  /// [api.ApiException].
  Future<List<ServiceSession>> sessions(String serviceId);
}

class RealSessionsRepository implements SessionsRepository {
  RealSessionsRepository(this._api, {DateTime Function()? now})
    : _now = now ?? DateTime.now;

  /// How far ahead the member can look (the API allows 31 days at most).
  static const days = 14;

  final api.BookingsApi _api;
  final DateTime Function() _now;

  @override
  Future<List<ServiceSession>> sessions(String serviceId) async {
    final now = _now();
    // The app does not know the gym's time zone. The phone's day is at most a day away from the gym's, so the range
    // starts a day early and the sessions that already started are dropped below, by their real start.
    final first = DateTime(now.year, now.month, now.day - 1);
    final last = DateTime(now.year, now.month, now.day + days);
    final rows = await _api.sessions(
      serviceId,
      from: api.GymDate(first.year, first.month, first.day),
      to: api.GymDate(last.year, last.month, last.day),
    );
    return [
      for (final row in rows)
        if (row.status == api.SessionStatus.scheduled &&
            row.startsAtUtc.isAfter(now.toUtc()))
          _session(row),
    ]..sort((a, b) => a.startsAt.compareTo(b.startsAt));
  }

  ServiceSession _session(api.ServiceSessionDto row) => ServiceSession(
    id: row.id,
    date: row.gymDate,
    time: row.gymStartTime,
    startsAt: row.startsAtUtc,
    capacity: row.capacity,
    spotsLeft: row.spotsLeft,
    coach: row.coach == null
        ? null
        : Coach(id: row.coach!.userId, name: row.coach!.displayName),
    spaceName: row.spaceName,
    myBookingStatus: _status(row.myBookingStatus),
  );

  /// Only the member's own open bookings arrive; a status this app does not know still counts as booked.
  BookingStatus? _status(api.BookingStatus? status) => switch (status) {
    null => null,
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
    api.BookingStatusUnknown() => BookingStatus.requested,
  };
}
