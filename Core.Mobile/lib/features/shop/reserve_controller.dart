import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/shop/reservations_providers.dart';
import 'package:gymhive/infrastructure/api/shop_api.dart'
    show newIdempotencyKey;
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';

/// Where one reservation stands.
sealed class ReserveState {
  const ReserveState();
}

class ReserveReady extends ReserveState {
  const ReserveReady({this.refusal, this.connectionFailed = false});

  /// Why the server refused the last try.
  final ShopError? refusal;

  /// The last try got no answer, so it may or may not have been reserved.
  final bool connectionFailed;
}

class ReserveSending extends ReserveState {
  const ReserveSending();
}

class ReserveDone extends ReserveState {
  const ReserveDone(this.reservation);

  final CreatedReservation reservation;
}

/// Reserves the product whose id is the argument.
final reserveControllerProvider = NotifierProvider.autoDispose
    .family<ReserveController, ReserveState, String>(ReserveController.new);

class ReserveController extends Notifier<ReserveState> {
  ReserveController(this.itemId);

  final String itemId;

  /// Kept until the server answers, so trying again after a lost connection
  /// can never reserve twice.
  String? _key;

  @override
  ReserveState build() => const ReserveReady();

  Future<void> reserve({
    required int quantity,
    required PayWith payWith,
  }) async {
    final repository = ref.read(shopRepositoryProvider);
    if (repository == null || state is! ReserveReady) return;
    // Finish even when the member leaves the page meanwhile.
    final link = ref.keepAlive();
    state = const ReserveSending();
    try {
      final reservation = await repository.reserve(
        itemId: itemId,
        quantity: quantity,
        payWith: payWith,
        idempotencyKey: _key ??= newIdempotencyKey(),
      );
      _key = null;
      state = ReserveDone(reservation);
    } on ShopException catch (exception) {
      _key = null;
      state = ReserveReady(refusal: exception.error);
    } catch (_) {
      state = const ReserveReady(connectionFailed: true);
    } finally {
      // Stock and balance changed, or were not what the page showed.
      ref
        ..invalidate(shopItemProvider(itemId))
        ..invalidate(shopItemsProvider)
        ..invalidate(shopWalletProvider)
        ..invalidate(shopReservationsProvider);
      link.close();
    }
  }
}
