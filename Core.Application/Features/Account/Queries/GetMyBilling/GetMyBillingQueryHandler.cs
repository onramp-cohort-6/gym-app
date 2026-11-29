using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;

namespace Core.Application.Features.Account.Queries.GetMyBilling;

public sealed class GetMyBillingQueryHandler(
    ICallerContextService callerContextService) : IRequestHandler<GetMyBillingQuery, Result<BillingResponse>>
{
    public async Task<Result<BillingResponse>> Handle(GetMyBillingQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<BillingResponse>.Failure(callerResult.Error);

        var billing = new BillingResponse(
            CurrentPlan: new CurrentPlanResponse(
                Plan: "Starter", Status: "active", BillingCycle: "monthly",
                NextPaymentDate: 1759276800L, Amount: 29m),
            PaymentMethods:
            [
                new PaymentMethodResponse(
                    CardId: "1", CardHolderName: "John Doe", CardType: "VISA",
                    ExpMonth: "12", ExpYear: "2026", Last4Number: "4242", Primary: true)
            ],
            TransactionHistory:
            [
                new TransactionResponse(
                    Id: "txn_1", Item: "Starter Plan", Status: "paid",
                    Amount: 29m, Date: 1751404800L)
            ]);

        return Result<BillingResponse>.Success(billing);
    }
}
