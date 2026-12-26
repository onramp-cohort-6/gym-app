import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';

/// The tab of My reservations.
final reservationViewProvider =
    NotifierProvider<ReservationViewNotifier, ReservationView>(
      ReservationViewNotifier.new,
    );

class ReservationViewNotifier extends Notifier<ReservationView> {
  @override
  ReservationView build() => ReservationView.active;

  void select(ReservationView view) => state = view;
}

/// `GET /me/shop-reservations` for one tab: the rows loaded so far and the
/// cursor of the next page. Loads again after a gym switch, and is dropped
/// when the page closes so a reservation collected at the counter never stays
/// "Reserved".
final shopReservationsProvider = AsyncNotifierProvider.autoDispose
    .family<ShopReservationsNotifier, ShopReservationsPage, ReservationView>(
      ShopReservationsNotifier.new,
    );

class ShopReservationsNotifier extends AsyncNotifier<ShopReservationsPage> {
  ShopReservationsNotifier(this.view);

  final ReservationView view;
  bool _isLoadingMore = false;

  @override
  Future<ShopReservationsPage> build() async {
    ref.watch(activeGymIdProvider);
    final repository = ref.watch(shopRepositoryProvider);
    if (repository == null) throw StateError('No shop data.');
    return repository.getReservations(view);
  }

  /// Adds the next page. Does nothing while loading or on the last page.
  Future<void> loadMore() async {
    final current = state.value;
    final repository = ref.read(shopRepositoryProvider);
    final cursor = current?.nextCursor;
    if (current == null || repository == null || cursor == null) return;
    if (_isLoadingMore) return;
    _isLoadingMore = true;
    try {
      final page = await repository.getReservations(view, cursor: cursor);
      // The page closed or the list was reloaded meanwhile (a gym switch):
      // this page no longer follows it.
      if (!ref.mounted || !identical(state.value, current)) return;
      state = AsyncData(
        ShopReservationsPage(
          items: [...current.items, ...page.items],
          nextCursor: page.nextCursor,
        ),
      );
    } catch (_) {
      // Keep what is loaded. The button is still there to try again.
    } finally {
      _isLoadingMore = false;
    }
  }
}

/// Cancels reservations. Its state is the id of the one on its way.
final cancelReservationProvider =
    NotifierProvider<CancelReservationController, String?>(
      CancelReservationController.new,
    );

class CancelReservationController extends Notifier<String?> {
  @override
  String? build() => null;

  /// Completes with the points returned, or null when another cancel is on
  /// its way. Throws what the repository throws.
  Future<int?> cancel(String reservationId) async {
    final repository = ref.read(shopRepositoryProvider);
    if (repository == null || state != null) return null;
    state = reservationId;
    try {
      return await repository.cancelReservation(reservationId);
    } finally {
      state = null;
      // Points and stock came back, or the row was not what the page showed.
      ref
        ..invalidate(shopReservationsProvider)
        ..invalidate(shopWalletProvider)
        ..invalidate(shopItemsProvider)
        ..invalidate(shopItemProvider);
    }
  }
}
