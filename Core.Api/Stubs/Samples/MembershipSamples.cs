using Core.Application.Features.Memberships.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>M2 samples: plans, subscriptions, dues and payments of the sample gym (USD).</summary>
public static class MembershipSamples
{
    public static readonly MembershipPlanDto Monthly = new(Guid.Parse("6a1d0002-0001-4000-8000-000000000001"), "Monthly", "Full gym access for 30 days.", 30, 45.00m, true, 1);
    public static readonly MembershipPlanDto Quarterly = new(Guid.Parse("6a1d0002-0001-4000-8000-000000000002"), "3 months", "Full gym access for 90 days.", 90, 120.00m, true, 2);
    public static readonly MembershipPlanDto Yearly = new(Guid.Parse("6a1d0002-0001-4000-8000-000000000003"), "Yearly", "Full gym access for a year, classes included.", 365, 400.00m, true, 3);
    public static readonly MembershipPlanDto Student = new(Guid.Parse("6a1d0002-0001-4000-8000-000000000004"), "Student monthly", "Discounted monthly plan, archived.", 30, 35.00m, false, 4);

    public static readonly IReadOnlyList<MembershipPlanDto> Plans = [Monthly, Quarterly, Yearly, Student];

    public static readonly SubscriptionDto LaylaYearly = new(Guid.Parse("6a1d0002-0002-4000-8000-000000000001"), Layla.Ref, Yearly.Id, Yearly.Name, new(2026, 3, 1), new(2027, 2, 28), SubscriptionStatus.Active, 400.00m, 40.00m, null, 0);
    public static readonly SubscriptionDto OmarMonthly = new(Guid.Parse("6a1d0002-0002-4000-8000-000000000002"), Omar.Ref, Monthly.Id, Monthly.Name, new(2026, 12, 1), new(2026, 12, 30), SubscriptionStatus.Active, 45.00m, 0.00m, null, 0);
    public static readonly SubscriptionDto SaraQuarterly = new(Guid.Parse("6a1d0002-0002-4000-8000-000000000003"), Sara.Ref, Quarterly.Id, Quarterly.Name, new(2026, 10, 15), new(2027, 1, 22), SubscriptionStatus.Frozen, 120.00m, 0.00m, null, 10);
    public static readonly SubscriptionDto KarimMonthly = new(Guid.Parse("6a1d0002-0002-4000-8000-000000000004"), Karim.Ref, Monthly.Id, Monthly.Name, new(2026, 10, 1), new(2026, 10, 30), SubscriptionStatus.Expired, 45.00m, 0.00m, null, 0);
    public static readonly SubscriptionDto NourMonthly = new(Guid.Parse("6a1d0002-0002-4000-8000-000000000005"), Nour.Ref, Monthly.Id, Monthly.Name, new(2026, 12, 10), new(2027, 1, 8), SubscriptionStatus.Active, 45.00m, 5.00m, null, 0);

    public static readonly IReadOnlyList<SubscriptionDto> Subscriptions = [LaylaYearly, OmarMonthly, SaraQuarterly, KarimMonthly, NourMonthly];

    public static readonly DueDto OmarDue = new(Guid.Parse("6a1d0002-0003-4000-8000-000000000001"), Omar.Ref, OmarMonthly.Id, 45.00m, new(2026, 12, 1), DueStatus.Overdue, null, null);
    public static readonly DueDto NourDue = new(Guid.Parse("6a1d0002-0003-4000-8000-000000000002"), Nour.Ref, NourMonthly.Id, 40.00m, new(2026, 12, 10), DueStatus.Open, null, null);
    public static readonly DueDto LaylaDue = new(Guid.Parse("6a1d0002-0003-4000-8000-000000000003"), Layla.Ref, LaylaYearly.Id, 360.00m, new(2026, 3, 1), DueStatus.Paid, Guid.Parse("6a1d0002-0004-4000-8000-000000000001"), null);
    public static readonly DueDto KarimDue = new(Guid.Parse("6a1d0002-0003-4000-8000-000000000004"), Karim.Ref, KarimMonthly.Id, 45.00m, new(2026, 10, 1), DueStatus.Waived, null, "Injured, agreed with the manager.");

    public static readonly IReadOnlyList<DueDto> Dues = [OmarDue, NourDue, LaylaDue, KarimDue];

    public static readonly PaymentDto LaylaPayment = new(Guid.Parse("6a1d0002-0004-4000-8000-000000000001"), Layla.Ref, 360.00m, PaymentMethod.Card, PaymentKind.Subscription, new(2026, 3, 1, 8, 15, 0, TimeSpan.Zero), "R-2026-0041", Maya.DisplayName, "Yearly plan, 10% loyalty discount.", [LaylaDue.Id]);
    public static readonly PaymentDto SaraPayment = new(Guid.Parse("6a1d0002-0004-4000-8000-000000000002"), Sara.Ref, 120.00m, PaymentMethod.Cash, PaymentKind.Subscription, new(2026, 10, 15, 16, 40, 0, TimeSpan.Zero), "R-2026-0187", Maya.DisplayName, null, []);
    public static readonly PaymentDto OmarShopPayment = new(Guid.Parse("6a1d0002-0004-4000-8000-000000000003"), Omar.Ref, 12.50m, PaymentMethod.Cash, PaymentKind.Shop, new(2026, 12, 16, 18, 5, 0, TimeSpan.Zero), "R-2026-0233", Maya.DisplayName, "Protein shake and towel.", []);

    public static readonly IReadOnlyList<PaymentDto> Payments = [OmarShopPayment, SaraPayment, LaylaPayment];

    public static ReceiptDto Receipt(PaymentDto payment)
    {
        var member = Everyone.First(m => m.UserId == payment.Member.UserId);
        return new(payment.Id, payment.ReceiptNumber, GymName, Address, Phone, LogoUrl, member.DisplayName, member.MemberNumber,
            payment.PaidAt, payment.Amount, Currency, payment.Method, payment.Kind, [new(payment.Note ?? payment.Kind.ToString(), payment.Amount)], payment.RecordedByName);
    }

    public static ReceiptSummaryDto Summary(PaymentDto payment) => new(payment.Id, payment.ReceiptNumber, payment.PaidAt, payment.Amount);
}
