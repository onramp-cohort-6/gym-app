/// Models for the shop routes in `docs/gym/api-contract.md` (M6 Gym shop).
/// The server decides prices, stock and limits: the app only shows them.
library;

import 'dart:math';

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

/// `GET /shop/items/{id}`: the row plus stock and the reservation settings.
class ShopItemDetails extends ShopItem {
  const ShopItemDetails({
    required super.id,
    required super.categoryId,
    required super.name,
    required super.photoUrl,
    required super.price,
    required super.pointsPrice,
    required super.isInStock,
    super.isActive,
    required this.description,
    required this.availableQuantity,
    required this.maxPerReservation,
    required this.reservationValidHours,
    required this.memberMayCancel,
  });

  final String? description;

  /// Null when the gym does not track the stock of this product.
  final int? availableQuantity;
  final int maxPerReservation;

  /// How long a reservation is held at the front desk.
  final int reservationValidHours;
  final bool memberMayCancel;

  bool get canReserve => isActive && isInStock && maxQuantity > 0;

  /// The most a member can reserve at once: the product's own limit, or what
  /// is left when that is less.
  int get maxQuantity =>
      min(maxPerReservation, availableQuantity ?? maxPerReservation);
}

/// Why the server refused, from the error code of the contract.
enum ShopError {
  itemNotFound('Shop.ItemNotFound'),
  outOfStock('Shop.OutOfStock'),
  quantityAboveMax('Shop.QuantityAboveMax'),
  insufficientPoints('Shop.InsufficientPoints'),
  pointsNotAccepted('Shop.PointsNotAccepted'),
  reservationNotFound('Shop.ReservationNotFound'),
  cancelNotAllowed('Shop.CancelNotAllowed'),
  reservationNotOpen('Shop.ReservationNotOpen'),

  /// A code this app does not know yet.
  other('');

  const ShopError(this.code);

  final String code;

  static ShopError fromCode(String code) =>
      values.firstWhere((error) => error.code == code, orElse: () => other);
}

/// A refusal by the server. Anything else that fails is a connection problem.
class ShopException implements Exception {
  const ShopException(this.error);

  final ShopError error;

  @override
  String toString() => 'ShopException(${error.code})';
}

/// How a reservation is paid.
enum PayWith { counter, points }

/// The body of `POST /shop/reservations`: the new reservation.
class CreatedReservation {
  const CreatedReservation({
    required this.number,
    required this.expiresAt,
    required this.pointsSpent,
    required this.amountDue,
    required this.balance,
  });

  /// Shown to the front desk, such as "R-0042".
  final String number;

  /// UTC. Collect it before this.
  final DateTime expiresAt;

  /// 0 when paid at the counter.
  final int pointsSpent;

  /// 0 when paid with points.
  final double amountDue;

  /// The member's points after it.
  final int balance;
}

/// The state of a reservation.
enum ReservationStatus {
  reserved('Reserved'),
  collected('Collected'),
  cancelled('Cancelled'),
  expired('Expired'),

  /// A status this app does not know yet. It is still listed.
  other('');

  const ReservationStatus(this.code);

  final String code;

  static ReservationStatus fromCode(String code) =>
      values.firstWhere((status) => status.code == code, orElse: () => other);
}

/// The `view` filter of `GET /me/shop-reservations`.
enum ReservationView { active, history }

/// One row of `GET /me/shop-reservations`.
class ShopReservation {
  const ShopReservation({
    required this.id,
    required this.number,
    required this.itemId,
    required this.itemName,
    required this.photoUrl,
    required this.quantity,
    required this.status,
    required this.payWith,
    required this.pointsSpent,
    required this.amountDue,
    required this.reservedAt,
    required this.expiresAt,
    required this.canCancel,
  });

  final String id;
  final String number;
  final String itemId;
  final String itemName;
  final String? photoUrl;
  final int quantity;
  final ReservationStatus status;
  final PayWith payWith;
  final int pointsSpent;
  final double amountDue;

  /// UTC.
  final DateTime reservedAt;

  /// UTC.
  final DateTime expiresAt;

  /// Decided by the server, from the product and the status.
  final bool canCancel;
}

/// One cursor page of reservations, newest first.
class ShopReservationsPage {
  const ShopReservationsPage({required this.items, required this.nextCursor});

  final List<ShopReservation> items;

  /// Null on the last page.
  final String? nextCursor;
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
