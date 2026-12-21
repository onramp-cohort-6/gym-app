import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/idempotency.dart';
import 'package:gymhive/infrastructure/api/core/paging.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/core/idempotency.dart'
    show newIdempotencyKey;
export 'package:gymhive/infrastructure/api/core/paging.dart'
    show CursorPage, OffsetPage;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        MyReservationDto,
        PayWith,
        PayWithKnown,
        PayWithUnknown,
        PayWithValue,
        ReservationCancelledDto,
        ReservationCreatedDto,
        ReservationFulfilledDto,
        ReservationStatus,
        ReservationStatusKnown,
        ReservationStatusUnknown,
        ReservationStatusValue,
        ReservationView,
        ReservationViewKnown,
        ReservationViewUnknown,
        ReservationViewValue,
        ShopCategoryDto,
        ShopItemDto,
        ShopItemRowDto,
        StaffReservationDto;

/// The gym shop (M6): the catalogue and reservations for members, and the reservations staff hand out. Every
/// method throws [ApiException] on failure. Category and product management (`shop.manage`) is the dashboard's.
///
/// Serves #89 (shop and product detail) and the "reservations to fulfil" shortcut of #84.
class ShopApi {
  ShopApi(this._client);

  final M6GymShopClient _client;

  Future<List<ShopCategoryDto>> categories() => guard(
    () async =>
        requirePayload((await _client.shopCategoriesGetCategories()).payload)
            .items,
  );

  /// One page of products, optionally of one category. [page] is 1-based; null uses the server's default.
  Future<OffsetPage<ShopItemRowDto>> items({
    String? categoryId,
    int? page,
    int? pageSize,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.shopItemsGetItems(
        categoryId: categoryId,
        page: page,
        pageSize: pageSize,
      )).payload,
    );
    return OffsetPage(
      items: result.items,
      page: result.page,
      pageSize: result.pageSize,
      totalCount: result.totalCount,
      totalPages: result.totalPages,
    );
  });

  Future<ShopItemDto> item(String itemId) => guard(
    () async =>
        requirePayload((await _client.shopItemsGetItem(id: itemId)).payload),
  );

  /// Reserves a product. Make [idempotencyKey] with [newIdempotencyKey] once per tap and pass the same key when
  /// retrying, so a repeat never reserves twice; without one, a new key is made for this call.
  Future<ReservationCreatedDto> reserve({
    required String itemId,
    required int quantity,
    required PayWith payWith,
    String? idempotencyKey,
  }) => guard(
    () async => requirePayload(
      (await _client.shopReservationsReserve(
        idempotencyKey: idempotencyKey ?? newIdempotencyKey(),
        body: CreateReservationRequest(
          itemId: itemId,
          quantity: quantity,
          payWith: payWith,
        ),
      )).payload,
    ),
  );

  /// The member's own reservations, open ones ([ReservationView.active]) or past ones.
  Future<CursorPage<MyReservationDto>> myReservations({
    ReservationView? view,
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.myShopReservationsGet(
        view: view,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });

  /// Cancels a reservation: the member's own, or any in the gym for staff with `shop.fulfil`.
  Future<ReservationCancelledDto> cancel(String reservationId) => guard(
    () async => requirePayload(
      (await _client.shopReservationsCancel(id: reservationId)).payload,
    ),
  );

  /// Staff with `shop.fulfil`: the gym's reservations, optionally of one status.
  Future<OffsetPage<StaffReservationDto>> staffReservations({
    ReservationStatus? status,
    int? page,
    int? pageSize,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.shopReservationsGetReservations(
        status: status,
        page: page,
        pageSize: pageSize,
      )).payload,
    );
    return OffsetPage(
      items: result.items,
      page: result.page,
      pageSize: result.pageSize,
      totalCount: result.totalCount,
      totalPages: result.totalPages,
    );
  });

  /// Staff with `shop.fulfil`: the member collected the reservation.
  Future<ReservationFulfilledDto> fulfil(String reservationId) => guard(
    () async => requirePayload(
      (await _client.shopReservationsFulfil(id: reservationId)).payload,
    ),
  );
}

final shopApiProvider = Provider<ShopApi>(
  (ref) => ShopApi(ref.watch(gymApiProvider).m6GymShop),
);

/// The reservation's timestamps as UTC [DateTime]s. A malformed value throws a [FormatException].
extension MyReservationDates on MyReservationDto {
  DateTime get reservedAtUtc => parseApiTimestamp(reservedAt);

  DateTime get expiresAtUtc => parseApiTimestamp(expiresAt);
}

/// The reservation's timestamps as UTC [DateTime]s. A malformed value throws a [FormatException].
extension StaffReservationDates on StaffReservationDto {
  DateTime get reservedAtUtc => parseApiTimestamp(reservedAt);

  DateTime get expiresAtUtc => parseApiTimestamp(expiresAt);

  DateTime? get collectedAtUtc => parseApiTimestampOrNull(collectedAt);
}

/// The new reservation's timestamps as UTC [DateTime]s.
extension ReservationCreatedDates on ReservationCreatedDto {
  DateTime get reservedAtUtc => parseApiTimestamp(reservedAt);

  DateTime get expiresAtUtc => parseApiTimestamp(expiresAt);
}

/// When the reservation was collected, as a UTC [DateTime].
extension ReservationFulfilledDates on ReservationFulfilledDto {
  DateTime get collectedAtUtc => parseApiTimestamp(collectedAt);
}
