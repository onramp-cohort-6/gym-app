using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Queries.GetMyBilling;

public sealed record GetMyBillingQuery : IQuery<BillingResponse>;

public sealed record BillingResponse(
    CurrentPlanResponse CurrentPlan,
    IReadOnlyList<PaymentMethodResponse> PaymentMethods,
    IReadOnlyList<TransactionResponse> TransactionHistory);

public sealed record CurrentPlanResponse(
    string Plan,
    string Status,
    string BillingCycle,
    long NextPaymentDate,
    decimal Amount);

public sealed record PaymentMethodResponse(
    string CardId,
    string CardHolderName,
    string CardType,
    string ExpMonth,
    string ExpYear,
    string Last4Number,
    bool Primary);

public sealed record TransactionResponse(
    string Id,
    string Item,
    string Status,
    decimal Amount,
    long Date);
