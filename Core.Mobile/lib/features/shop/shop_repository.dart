import 'package:gymhive/features/shop/shop_models.dart';

/// Where the shop gets its data. Widgets go through the providers in
/// `shop_providers.dart`.
///
/// Today only `SampleShopRepository` exists. The real one calls the API
/// through the generated client (#65) once it lands.
abstract interface class ShopRepository {
  /// True while the data is sample data. The screens then show a banner.
  bool get usesSampleData;

  /// `GET /shop/categories`, in the gym's order.
  Future<List<ShopCategory>> getCategories();

  /// `GET /shop/items`. [page] starts at 1. A null [categoryId] is all.
  Future<ShopItemsPage> getItems({required int page, String? categoryId});

  /// `GET /shop/items/{id}`. Throws a [ShopException] for an unknown product.
  Future<ShopItemDetails> getItem(String id);

  /// `POST /shop/reservations`. Throws a [ShopException] when refused.
  ///
  /// [idempotencyKey] is the `Idempotency-Key` header. Reuse it when retrying
  /// the same reservation, so a repeat never reserves twice.
  Future<CreatedReservation> reserve({
    required String itemId,
    required int quantity,
    required PayWith payWith,
    required String idempotencyKey,
  });

  /// The points balance and the gym's currency, from their own routes.
  Future<ShopWallet> getWallet();
}
