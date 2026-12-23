/// Models for the shop routes in `docs/gym/api-contract.md` (M6 Gym shop).
/// The server decides prices, stock and limits: the app only shows them.
library;

/// One row of `GET /shop/categories`.
class ShopCategory {
  const ShopCategory({
    required this.id,
    required this.name,
    this.isActive = true,
  });

  final String id;

  /// Written by the gym, so it is not translated.
  final String name;

  /// False only for staff, who also receive switched-off categories.
  final bool isActive;
}

/// One row of `GET /shop/items`.
class ShopItem {
  const ShopItem({
    required this.id,
    required this.categoryId,
    required this.name,
    required this.photoUrl,
    required this.price,
    required this.pointsPrice,
    required this.isInStock,
    this.isActive = true,
  });

  final String id;
  final String categoryId;
  final String name;
  final String? photoUrl;

  /// The price at the counter, in the gym's currency.
  final double price;

  /// Null means the product cannot be paid with points.
  final int? pointsPrice;
  final bool isInStock;

  /// False only for staff, who also receive switched-off products.
  final bool isActive;
}

/// One offset page of `GET /shop/items`.
class ShopItemsPage {
  const ShopItemsPage({
    required this.items,
    required this.page,
    required this.totalPages,
  });

  final List<ShopItem> items;
  final int page;
  final int totalPages;
}

/// What the shop needs to know about the member's side of a price.
class ShopWallet {
  const ShopWallet({required this.balance, required this.currency});

  /// Points to spend, from `GET /me/points`.
  final int balance;

  /// The gym's ISO 4217 code, from `GET /auth/my-workspaces`. Null until the
  /// gym sets one.
  final String? currency;
}
