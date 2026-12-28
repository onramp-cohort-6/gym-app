import 'package:gymhive/features/services/bookings_repository.dart';
import 'package:gymhive/features/services/services_models.dart';

import 'fake_services_repository.dart';

/// Stands in for the API in tests only: serves the sample bookings of [FakeServicesRepository] in one page, and
/// records the Idempotency-Key of every booking call.
class FakeBookingsRepository implements BookingsRepository {
  FakeBookingsRepository(this._services);

  final FakeServicesRepository _services;

  /// The key sent with each booking call, in order.
  final keys = <String>[];

  @override
  Future<BookingCreated> book(
    String sessionId, {
    String? note,
    required String idempotencyKey,
  }) {
    keys.add(idempotencyKey);
    return _services.book(sessionId, note: note);
  }

  @override
  Future<BookingPage> myBookings(MyBookingView view, {String? cursor}) async =>
      BookingPage(items: await _services.myBookings(view));

  @override
  Future<void> withdraw(String bookingId) => _services.withdraw(bookingId);

  @override
  Future<CancelOutcome> requestCancel(String bookingId) =>
      _services.requestCancel(bookingId);
}
