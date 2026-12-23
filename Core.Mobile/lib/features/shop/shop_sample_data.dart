import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_repository.dart';

/// Sample shop data for debug builds only, until the generated API client
/// (#65) lands. Products and prices are those of the API's sample endpoints
/// (`Core.Api/Stubs/Samples/ShopSamples.cs`); the balance is the one of its
/// points samples. The screens mark them with a "Sample data" banner.
class SampleShopRepository implements ShopRepository {
  SampleShopRepository({this.latency = const Duration(milliseconds: 400)});

  final Duration latency;

  static const _balance = 1940;

  @override
  bool get usesSampleData => true;

  static String _categoryId(int n) => '6a1d0006-0001-4000-8000-00000000000$n';

  /// The id of sample product [n], from 1 to 9.
  static String itemId(int n) => '6a1d0006-0002-4000-8000-00000000000$n';

  static final _categories = [
    ShopCategory(id: _categoryId(1), name: 'Shakes'),
    ShopCategory(id: _categoryId(2), name: 'Snacks'),
    ShopCategory(id: _categoryId(3), name: 'Supplements'),
    ShopCategory(id: _categoryId(4), name: 'Merchandise'),
    ShopCategory(id: _categoryId(5), name: 'Seasonal', isActive: false),
  ];

  static ShopItem _item(
    int n,
    int category,
    String name,
    double price,
    int? pointsPrice, {
    bool isInStock = true,
    bool isActive = true,
  }) => ShopItem(
    id: itemId(n),
    categoryId: _categoryId(category),
    name: name,
    photoUrl: null,
    price: price,
    pointsPrice: pointsPrice,
    isInStock: isInStock,
    isActive: isActive,
  );

  static final _items = [
    _item(1, 1, 'Chocolate protein shake', 4, 75),
    _item(2, 1, 'Banana oat shake', 3.5, 60),
    _item(3, 2, 'Protein bar', 2.5, 45),
    _item(4, 2, 'Rice cakes', 1.5, null),
    _item(5, 3, 'Creatine monohydrate 300 g', 28, null),
    _item(6, 3, 'Whey protein 1 kg', 45, null, isInStock: false),
    _item(7, 4, 'Iron Cedar T-shirt', 15, 300),
    _item(8, 4, 'Shaker bottle', 6, 120),
    _item(9, 5, 'Ramadan dates box', 5, 90, isInStock: false, isActive: false),
  ];

  @override
  Future<List<ShopCategory>> getCategories() async {
    await Future<void>.delayed(latency);
    return _categories;
  }

  @override
  Future<ShopItemsPage> getItems({
    required int page,
    String? categoryId,
  }) async {
    await Future<void>.delayed(latency);
    return ShopItemsPage(
      items: [
        for (final item in _items)
          if (categoryId == null || item.categoryId == categoryId) item,
      ],
      page: page,
      totalPages: 1,
    );
  }

  @override
  Future<ShopWallet> getWallet() async {
    await Future<void>.delayed(latency);
    return const ShopWallet(balance: _balance, currency: 'USD');
  }
}
