using System.Text.Json.Serialization;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Memberships.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<SubscriptionStatus>))]
public enum SubscriptionStatus { Active, Frozen, Expired, Cancelled }

[JsonConverter(typeof(JsonStringEnumConverter<DueStatus>))]
public enum DueStatus { Open, Paid, Overdue, Waived }

[JsonConverter(typeof(JsonStringEnumConverter<PaymentMethod>))]
public enum PaymentMethod { Cash, Card, Transfer, Other }

[JsonConverter(typeof(JsonStringEnumConverter<PaymentKind>))]
public enum PaymentKind { Subscription, Shop, Service, Other }

public sealed record MembershipPlanDto(Guid Id, string Name, string? Description, int DurationDays, decimal Price, bool IsActive, int SortOrder);

public sealed record CreateMembershipPlanRequest(string Name, string? Description, int DurationDays, decimal Price, int SortOrder);

public sealed record UpdateMembershipPlanRequest(string Name, string? Description, int DurationDays, decimal Price, int SortOrder);

public sealed record SubscriptionDto(
    Guid Id, MemberRef Member, Guid PlanId, string PlanName, DateOnly StartsOn, DateOnly ExpiresOn, SubscriptionStatus Status,
    decimal PriceAtPurchase, decimal DiscountAmount, Guid? RenewedFromId, int FrozenDays);

public sealed record CreateSubscriptionRequest(Guid UserId, Guid PlanId, DateOnly StartsOn, decimal? DiscountAmount);

/// <summary>A new or renewed subscription and its due. <c>Due</c> is null while <c>gym.accounting</c> is off (#432).</summary>
public sealed record SubscriptionCreatedDto(SubscriptionDto Subscription, DueDto? Due);

public sealed record DueDto(Guid Id, MemberRef Member, Guid? SubscriptionId, decimal Amount, DateOnly DueOn, DueStatus Status, Guid? PaymentId, string? WaivedReason);

public sealed record WaiveDueRequest(string Reason);

public sealed record RecordPaymentRequest(Guid UserId, decimal Amount, PaymentMethod Method, PaymentKind Kind, IReadOnlyList<Guid> DueIds, string? Note);

public sealed record PaymentDto(
    Guid Id, MemberRef Member, decimal Amount, PaymentMethod Method, PaymentKind Kind, DateTimeOffset PaidAt, string ReceiptNumber,
    string RecordedByName, string? Note, IReadOnlyList<Guid> DueIds);

public sealed record ReceiptLineDto(string Description, decimal Amount);

public sealed record ReceiptDto(
    Guid PaymentId, string ReceiptNumber, string GymName, string? GymAddress, string? GymPhone, string? GymLogoUrl, string MemberName,
    string? MemberNumber, DateTimeOffset PaidAt, decimal Amount, string Currency, PaymentMethod Method, PaymentKind Kind,
    IReadOnlyList<ReceiptLineDto> Lines, string RecordedByName);

public sealed record ReceiptSummaryDto(Guid PaymentId, string ReceiptNumber, DateTimeOffset PaidAt, decimal Amount);

public sealed record MyMembershipDto(SubscriptionDto? CurrentSubscription, IReadOnlyList<DueDto> OpenDues, IReadOnlyList<ReceiptSummaryDto> RecentReceipts);
