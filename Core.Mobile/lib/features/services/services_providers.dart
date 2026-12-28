import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_repository.dart';
import 'package:gymhive/features/services/sessions_repository.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart'
    show bookingsApiProvider;

final servicesRepositoryProvider = Provider<ServicesRepository>(
  (ref) => FakeServicesRepository(),
);

// Services, their slots and the bookings belong to one gym: each provider
// watches [activeGymIdProvider], so a gym switch reloads them.
final sessionsRepositoryProvider = Provider<SessionsRepository>(
  (ref) => RealSessionsRepository(ref.watch(bookingsApiProvider)),
);

final servicesProvider = FutureProvider.autoDispose<List<Service>>((ref) {
  ref.watch(activeGymIdProvider);
  return ref.watch(servicesRepositoryProvider).services();
});

final serviceProvider = FutureProvider.autoDispose.family<Service, String>((
  ref,
  id,
) {
  ref.watch(activeGymIdProvider);
  return ref.watch(servicesRepositoryProvider).service(id);
});

final sessionsProvider = FutureProvider.autoDispose
    .family<List<ServiceSession>, String>((ref, serviceId) {
      ref.watch(activeGymIdProvider);
      return ref.watch(sessionsRepositoryProvider).sessions(serviceId);
    });

enum BookStatus { idle, submitting, done, failure }

class BookState {
  const BookState(this.status, {this.result, this.failure});

  const BookState.idle() : this(BookStatus.idle);

  final BookStatus status;
  final BookingCreated? result;
  final BookingFailure? failure;
}

/// Sends the booking request for one session.
final bookSessionProvider =
    NotifierProvider.autoDispose<BookSessionNotifier, BookState>(
      BookSessionNotifier.new,
    );

class BookSessionNotifier extends Notifier<BookState> {
  @override
  BookState build() => const BookState.idle();

  Future<void> submit(String sessionId, {String? note}) async {
    if (state.status == BookStatus.submitting) return;
    state = const BookState(BookStatus.submitting);
    try {
      final result = await ref
          .read(servicesRepositoryProvider)
          .book(sessionId, note: note);
      state = BookState(BookStatus.done, result: result);
    } on Object catch (error) {
      state = BookState(
        BookStatus.failure,
        failure: error is BookingException
            ? error.failure
            : BookingFailure.network,
      );
    }
  }

  void reset() => state = const BookState.idle();
}

/// One list of My bookings.
final myBookingsProvider = FutureProvider.autoDispose
    .family<List<MyBooking>, MyBookingView>((ref, view) {
      ref.watch(activeGymIdProvider);
      return ref.watch(servicesRepositoryProvider).myBookings(view);
    });

/// Withdraws a requested booking or asks to cancel an approved one. True when
/// it worked; the lists are read again either way, since the server decides.
Future<bool> changeBooking(
  WidgetRef ref,
  MyBooking booking, {
  required bool withdraw,
}) async {
  final repository = ref.read(servicesRepositoryProvider);
  try {
    if (withdraw) {
      await repository.withdraw(booking.id);
    } else {
      await repository.requestCancel(booking.id);
    }
    return true;
  } on Object {
    return false;
  } finally {
    ref.invalidate(myBookingsProvider);
  }
}
