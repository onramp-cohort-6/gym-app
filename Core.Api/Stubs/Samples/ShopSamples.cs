using Core.Application.Features.Shop.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>
/// M6 shop sample data: categories (<c>6a1d0006-0001-…</c>), products (<c>6a1d0006-0002-…</c>) and reservations
/// (<c>6a1d0006-0003-…</c>). Layla's reservations match her points history in the M4 samples (R-0041 spent 150, R-0037 refunded).
/// </summary>
public static class ShopSamples
{
    /// <summary>Layla's points balance (same value as the M4 points samples).</summary>
    public const int LaylaBalance = 540;

    private static Guid CategoryId(int n) => Guid.Parse($"6a1d0006-0001-4000-8000-{n:D12}");

    public static readonly IReadOnlyList<ShopCategoryDto> Categories =
    [
        new(CategoryId(1), "Shakes", 1, true),
        new(CategoryId(2), "Snacks", 2, true),
        new(CategoryId(3), "Supplements", 3, true),
        new(CategoryId(4), "Merchandise", 4, true),
        new(CategoryId(5), "Seasonal", 5, false),
    ];

    private static ShopItemDto Item(int n, int category, string name, string description, decimal price, int? points, int? stock,
        int max = 3, int validHours = 24, bool mayCancel = true, bool active = true)
    {
        var media = Guid.Parse($"6a1d0006-0009-4000-8000-{n:D12}");
        return new ShopItemDto(Guid.Parse($"6a1d0006-0002-4000-8000-{n:D12}"), CategoryId(category), name,
            $"https://cdn.example.com/media/{media}.webp", price, points, stock is null or > 0, active, description, stock, max, validHours,
            mayCancel, media, stock is not null, stock);
    }

    public static readonly IReadOnlyList<ShopItemDto> Items =
    [
        Item(1, 1, "Chocolate protein shake", "30 g whey, milk or water, blended at the bar.", 4.00m, 75, null),
        Item(2, 1, "Banana oat shake", "Banana, oats, honey and whey.", 3.50m, 60, null),
        Item(3, 2, "Protein bar", "Peanut and caramel, 20 g protein.", 2.50m, 45, 34),
        Item(4, 2, "Rice cakes", "Pack of four, lightly salted.", 1.50m, null, 12),
        Item(5, 3, "Creatine monohydrate 300 g", "Unflavoured, 60 servings.", 28.00m, null, 6, max: 1, validHours: 48),
        Item(6, 3, "Whey protein 1 kg", "Chocolate flavour.", 45.00m, null, 0, max: 1, validHours: 48),
        Item(7, 4, "Iron Cedar T-shirt", "Black cotton tee with the gym logo. Sizes S to XL.", 15.00m, 300, 18, max: 2, validHours: 72),
        Item(8, 4, "Shaker bottle", "700 ml, leak-proof lid.", 6.00m, 120, 25, mayCancel: false),
        Item(9, 5, "Ramadan dates box", "Seasonal, back next year.", 5.00m, 90, 0, active: false),
    ];

    public static ShopItemDto Find(Guid id) => Items.FirstOrDefault(i => i.Id == id) ?? Items[0] with { Id = id };

    public static ShopItemRowDto Row(ShopItemDto i) => new(i.Id, i.CategoryId, i.Name, i.PhotoUrl, i.Price, i.PointsPrice, i.IsInStock, i.IsActive);

    private static StaffReservationDto Reservation(int n, int number, SampleMember member, int item, int quantity, ReservationStatus status,
        PayWith payWith, int hoursAgo, SampleMember? handledBy = null)
    {
        var i = Items[item - 1];
        var reserved = Now.AddHours(-hoursAgo);
        var points = payWith == PayWith.Points ? (i.PointsPrice ?? 0) * quantity : 0;
        return new StaffReservationDto(Guid.Parse($"6a1d0006-0003-4000-8000-{n:D12}"), $"R-{number:D4}", i.Id, i.Name, i.PhotoUrl, quantity,
            status, payWith, points, payWith == PayWith.Counter ? i.Price * quantity : 0.00m, reserved, reserved.AddHours(i.ReservationValidHours),
            status == ReservationStatus.Reserved && i.MemberMayCancel, member.UserId, member.DisplayName, handledBy?.DisplayName,
            status == ReservationStatus.Collected ? reserved.AddHours(3) : null);
    }

    public static readonly IReadOnlyList<StaffReservationDto> All =
    [
        Reservation(1, 43, Layla, 7, 1, ReservationStatus.Reserved, PayWith.Counter, 2),
        Reservation(2, 42, Omar, 2, 1, ReservationStatus.Reserved, PayWith.Points, 5),
        Reservation(3, 41, Layla, 1, 2, ReservationStatus.Collected, PayWith.Points, 5 * 24, Maya),
        Reservation(4, 40, Sara, 5, 1, ReservationStatus.Collected, PayWith.Counter, 6 * 24, Maya),
        Reservation(5, 39, Layla, 3, 2, ReservationStatus.Expired, PayWith.Counter, 9 * 24),
        Reservation(6, 37, Layla, 1, 1, ReservationStatus.Cancelled, PayWith.Points, 22 * 24),
    ];

    public static MyReservationDto Mine(StaffReservationDto r) =>
        new(r.Id, r.ReservationNumber, r.ItemId, r.ItemName, r.PhotoUrl, r.Quantity, r.Status, r.PayWith, r.PointsSpent, r.AmountDue,
            r.ReservedAt, r.ExpiresAt, r.CanCancel);

    public static IReadOnlyList<MyReservationDto> LaylaView(ReservationView view) =>
        [.. All.Where(r => r.UserId == Layla.UserId)
            .Where(r => (r.Status == ReservationStatus.Reserved) == (view == ReservationView.Active))
            .Select(Mine)];

    public static StaffReservationDto Reservation(Guid id) => All.FirstOrDefault(r => r.Id == id) ?? All[0] with { Id = id };
}
