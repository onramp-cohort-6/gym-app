import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/bookings_repository.dart';
import 'package:gymhive/features/services/services_repository.dart';
import 'package:gymhive/features/services/sessions_repository.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart'
    show bookingsApiProvider, newIdempotencyKey;

final servicesRepositoryProvider = Provider<ServicesRepository>(
  (ref) => FakeServicesRepository(),
);

// Services, their slots and the bookings belong to one gym: each provider
// watches [activeGymIdProvider], so a gym switch reloads them.
final sessionsRepositoryProvider = Provider<SessionsRepository>(
  (ref) => RealSessionsRepository(ref.watch(bookingsApiProvider)),
);

final bookingsRepositoryProvider = Provider<BookingsRepository>(
  (ref) => RealBookingsRepository(ref.watch(bookingsApiProvider)),
);

/// Whether withdraw and cancel request work. They show nothing and call nothing until #511 connects them.
final bookingActionsAvailableProvider = Provider<bool>((ref) => false);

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
  // The key of the request on its way or the one that just failed: the same key is sent again for the same session
  // and note, so a retry never books twice. A different session or note is a new request with a new key.
  String? _key;
  String? _keyFor;

  @override
  BookState build() => const BookState.idle();

  Future<void> submit(String sessionId, {String? note}) async {
    if (state.status == BookStatus.submitting) return;
    final request = '$sessionId\n${note ?? ''}';
    if (_keyFor != request) {
      _keyFor = request;
      _key = newIdempotencyKey();
    }
    state = const BookState(BookStatus.submitting);
    try {
      final result = await ref
          .read(bookingsRepositoryProvider)
          .book(sessionId, note: note, idempotencyKey: _key!);
      _key = _keyFor = null;
      state = BookState(BookStatus.done, result: result);
      // The session has one place less and a booking of mine now; the lists read again.
      ref.invalidate(myBookingsProvider);
      ref.invalidate(sessionsProvider);
    } on Object catch (error) {
      state = BookState(
        BookStatus.failure,
        failure: error is BookingException
            ? error.failure
            : BookingFailure.other,
      );
    }
  }

  void reset() => state = const BookState.idle();
}

/// One page of the member's bookings in a view, with the rows loaded so far and the cursor of the next page.
final myBookingsProvider = AsyncNotifierProvider.autoDispose
    .family<MyBookingsNotifier, BookingPage, MyBookingView>(
      MyBookingsNotifier.new,
    );

class MyBookingsNotifier extends AsyncNotifier<BookingPage> {
  MyBookingsNotifier(this.view);

  final MyBookingView view;
  bool _isLoadingMore = false;

  @override
  Future<BookingPage> build() {
    ref.watch(activeGymIdProvider);
    return ref.watch(bookingsRepositoryProvider).myBookings(view);
  }

  /// Adds the next page. Does nothing while loading or on the last page. False when the page could not be read.
  Future<bool> loadMore() async {
    final current = state.value;
    final cursor = current?.nextCursor;
    if (current == null || cursor == null || _isLoadingMore) return true;
    _isLoadingMore = true;
    try {
      final page = await ref
          .read(bookingsRepositoryProvider)
          .myBookings(view, cursor: cursor);
      if (!ref.mounted || !identical(state.value, current)) return true;
      state = AsyncData(
        BookingPage(
          items: [...current.items, ...page.items],
          nextCursor: page.nextCursor,
        ),
      );
      return true;
    } on Object {
      // Keep what is loaded. The button is still there to try again.
      return false;
    } finally {
      _isLoadingMore = false;
    }
  }
}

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
