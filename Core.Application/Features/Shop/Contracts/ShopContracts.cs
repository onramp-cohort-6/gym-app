using System.Text.Json.Serialization;

namespace Core.Application.Features.Shop.Contracts;

/// <summary>How a reservation is paid (ER: <c>ShopReservations.PayWith</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PayWith>))]
public enum PayWith
{
    Counter,
    Points,
}

/// <summary>State of a reservation (ER: <c>ShopReservations.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReservationStatus>))]
public enum ReservationStatus
{
    Reserved,
    Collected,
    Cancelled,
    Expired,
}

/// <summary>Which of the caller's reservations <c>GET /me/shop-reservations</c> lists.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReservationView>))]
public enum ReservationView
{
    Active,
    History,
}

/// <summary>A shop category. SortOrder and IsActive are set only for <c>shop.manage</c>, who also sees inactive ones.</summary>
public sealed record ShopCategoryDto(Guid Id, string Name, int? SortOrder, bool? IsActive);

/// <summary>Body of <c>POST /shop/categories</c>.</summary>
public sealed record CreateShopCategoryRequest(string Name, int SortOrder);

/// <summary>Body of <c>PUT /shop/categories/{id}</c>; a category is switched off with IsActive, never deleted.</summary>
public sealed record UpdateShopCategoryRequest(string Name, int SortOrder, bool IsActive);

/// <summary>
/// One row of <c>GET /shop/items</c>. <see cref="PointsPrice"/> null means points are not accepted.
/// <see cref="IsActive"/> is false only for <c>shop.manage</c>, who also sees inactive products.
/// </summary>
public sealed record ShopItemRowDto(Guid Id, Guid CategoryId, string Name, string? PhotoUrl, decimal Price, int? PointsPrice, bool IsInStock, bool IsActive);

/// <summary>
/// One product: the list fields plus description, stock and reservation settings. Also returned by create and update;
/// MediaAssetId, TrackStock and StockQuantity are the stored product fields <c>shop.manage</c> edits.
/// </summary>
public sealed record ShopItemDto(
    Guid Id,
    Guid CategoryId,
    string Name,
    string? PhotoUrl,
    decimal Price,
    int? PointsPrice,
    bool IsInStock,
    bool IsActive,
    string? Description,
    int? AvailableQuantity,
    int MaxPerReservation,
    int ReservationValidHours,
    bool MemberMayCancel,
    Guid? MediaAssetId,
    bool TrackStock,
    int? StockQuantity);

/// <summary>Body of <c>POST /shop/items</c> and <c>PUT /shop/items/{id}</c>; a product is switched off with IsActive, never deleted.</summary>
public sealed record SaveShopItemRequest(
    Guid CategoryId,
    string Name,
    string? Description,
    Guid? MediaAssetId,
    decimal Price,
    int? PointsPrice,
    bool TrackStock,
    int? StockQuantity,
    int MaxPerReservation,
    int ReservationValidHours,
    bool MemberMayCancel,
    bool IsActive);

/// <summary>Body of <c>POST /shop/reservations</c>.</summary>
public sealed record CreateReservationRequest(Guid ItemId, int Quantity, PayWith PayWith);

/// <summary>A new reservation. ReservationNumber is shown as R-0042; Balance is the caller's points after it.</summary>
public sealed record ReservationCreatedDto(
    Guid Id,
    string ReservationNumber,
    ReservationStatus Status,
    DateTimeOffset ReservedAt,
    DateTimeOffset ExpiresAt,
    int PointsSpent,
    decimal AmountDue,
    int Balance);

/// <summary>One of the caller's reservations.</summary>
public sealed record MyReservationDto(
    Guid Id,
    string ReservationNumber,
    Guid ItemId,
    string ItemName,
    string? PhotoUrl,
    int Quantity,
    ReservationStatus Status,
    PayWith PayWith,
    int PointsSpent,
    decimal AmountDue,
    DateTimeOffset ReservedAt,
    DateTimeOffset ExpiresAt,
    bool CanCancel);

/// <summary>One row of the staff reservations list: the member fields plus who reserved and who handed it over.</summary>
public sealed record StaffReservationDto(
    Guid Id,
    string ReservationNumber,
    Guid ItemId,
    string ItemName,
    string? PhotoUrl,
    int Quantity,
    ReservationStatus Status,
    PayWith PayWith,
    int PointsSpent,
    decimal AmountDue,
    DateTimeOffset ReservedAt,
    DateTimeOffset ExpiresAt,
    bool CanCancel,
    Guid UserId,
    string MemberName,
    string? HandledByName,
    DateTimeOffset? CollectedAt);

/// <summary>A cancelled reservation; Balance is set only when the member cancelled their own.</summary>
public sealed record ReservationCancelledDto(Guid Id, ReservationStatus Status, int PointsReturned, int? Balance);

/// <summary>A reservation handed over at the counter.</summary>
public sealed record ReservationFulfilledDto(Guid Id, ReservationStatus Status, DateTimeOffset CollectedAt);
