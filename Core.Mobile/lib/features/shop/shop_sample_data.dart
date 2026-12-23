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

  /// A null [stock] is a product whose stock the gym does not track.
  static ShopItemDetails _item(
    int n,
    int category,
    String name,
    String description,
    double price,
    int? pointsPrice,
    int? stock, {
    int max = 3,
    int validHours = 24,
    bool mayCancel = true,
    bool isActive = true,
  }) => ShopItemDetails(
    id: itemId(n),
    categoryId: _categoryId(category),
    name: name,
    photoUrl: null,
    price: price,
    pointsPrice: pointsPrice,
    isInStock: stock == null || stock > 0,
    isActive: isActive,
    description: description,
    availableQuantity: stock,
    maxPerReservation: max,
    reservationValidHours: validHours,
    memberMayCancel: mayCancel,
  );

  static final _items = [
    _item(
      1,
      1,
      'Chocolate protein shake',
      '30 g whey, milk or water, blended at the bar.',
      4,
      75,
      null,
    ),
    _item(
      2,
      1,
      'Banana oat shake',
      'Banana, oats, honey and whey.',
      3.5,
      60,
      null,
    ),
    _item(
      3,
      2,
      'Protein bar',
      'Peanut and caramel, 20 g protein.',
      2.5,
      45,
      34,
    ),
    _item(4, 2, 'Rice cakes', 'Pack of four, lightly salted.', 1.5, null, 12),
    _item(
      5,
      3,
      'Creatine monohydrate 300 g',
      'Unflavoured, 60 servings.',
      28,
      null,
      6,
      max: 1,
      validHours: 48,
    ),
    _item(
      6,
      3,
      'Whey protein 1 kg',
      'Chocolate flavour.',
      45,
      null,
      0,
      max: 1,
      validHours: 48,
    ),
    _item(
      7,
      4,
      'Iron Cedar T-shirt',
      'Black cotton tee with the gym logo. Sizes S to XL.',
      15,
      300,
      18,
      max: 2,
      validHours: 72,
    ),
    _item(
      8,
      4,
      'Shaker bottle',
      '700 ml, leak-proof lid.',
      6,
      120,
      25,
      mayCancel: false,
    ),
    _item(
      9,
      5,
      'Ramadan dates box',
      'Seasonal, back next year.',
      5,
      90,
      0,
      isActive: false,
    ),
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
  Future<ShopItemDetails> getItem(String id) async {
    await Future<void>.delayed(latency);
    return _items.firstWhere(
      (item) => item.id == id,
      orElse: () => throw const ShopException(ShopError.itemNotFound),
    );
  }

  @override
  Future<ShopWallet> getWallet() async {
    await Future<void>.delayed(latency);
    return const ShopWallet(balance: _balance, currency: 'USD');
  }
}
