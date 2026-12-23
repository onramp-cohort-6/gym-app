import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_repository.dart';
import 'package:gymhive/features/shop/shop_sample_data.dart';

/// The shop data source. Sample data in debug builds; null in release builds
/// until the real API client (#65) lands, so the screens show a coming-soon
/// state there and make no request.
final shopRepositoryProvider = Provider<ShopRepository?>(
  (ref) => kDebugMode ? SampleShopRepository() : null,
);

/// Throws when there is no data source; the pages check
/// [shopRepositoryProvider] first. Watching the active gym makes every shop
/// provider reload when the member switches gym.
ShopRepository _repository(Ref ref) {
  ref.watch(activeGymIdProvider);
  return ref.watch(shopRepositoryProvider) ??
      (throw StateError('No shop data.'));
}

/// `GET /shop/categories`, without the switched-off ones staff also receive.
final shopCategoriesProvider = FutureProvider<List<ShopCategory>>((ref) async {
  final categories = await _repository(ref).getCategories();
  return [
    for (final category in categories)
      if (category.isActive) category,
  ];
});

/// The category filter above the products. Null is all.
final shopCategoryFilterProvider =
    NotifierProvider<ShopCategoryFilter, String?>(ShopCategoryFilter.new);

class ShopCategoryFilter extends Notifier<String?> {
  @override
  String? build() {
    // A category id belongs to one gym, so a gym switch clears the filter.
    ref.watch(activeGymIdProvider);
    return null;
  }

  void select(String? categoryId) => state = categoryId;
}

/// `GET /shop/items` for the selected category, every page, without the
/// switched-off products staff also receive.
final shopItemsProvider = FutureProvider<List<ShopItem>>((ref) async {
  final repository = _repository(ref);
  final categoryId = ref.watch(shopCategoryFilterProvider);
  final items = <ShopItem>[];
  for (var page = 1, totalPages = 1; page <= totalPages; page++) {
    final result = await repository.getItems(
      page: page,
      categoryId: categoryId,
    );
    items.addAll(result.items.where((item) => item.isActive));
    totalPages = result.totalPages;
  }
  return items;
});

/// `GET /shop/items/{id}`. No automatic retry: an unknown product stays
/// unknown, and the page has its own retry button.
final shopItemProvider = FutureProvider.autoDispose
    .family<ShopItemDetails, String>(
      (ref, id) => _repository(ref).getItem(id),
      retry: (_, _) => null,
    );

/// The member's points and the gym's currency.
final shopWalletProvider = FutureProvider<ShopWallet>(
  (ref) => _repository(ref).getWallet(),
);
