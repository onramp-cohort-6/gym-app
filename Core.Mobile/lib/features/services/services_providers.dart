import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_repository.dart';

final servicesRepositoryProvider = Provider<ServicesRepository>(
  (ref) => FakeServicesRepository(),
);

final servicesProvider = FutureProvider.autoDispose<List<Service>>(
  (ref) => ref.watch(servicesRepositoryProvider).services(),
);

final serviceProvider = FutureProvider.autoDispose.family<Service, String>(
  (ref, id) => ref.watch(servicesRepositoryProvider).service(id),
);

final sessionsProvider = FutureProvider.autoDispose
    .family<List<ServiceSession>, String>(
      (ref, serviceId) =>
          ref.watch(servicesRepositoryProvider).sessions(serviceId),
    );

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
