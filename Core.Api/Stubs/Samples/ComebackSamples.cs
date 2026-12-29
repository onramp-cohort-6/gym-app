using Core.Application.Features.Comeback.Contracts;

namespace Core.Api.Stubs.Samples;

/// <summary>M10 sample data: the holdout share the approval stub uses and one set of results.</summary>
public static class ComebackSamples
{
    public static readonly ComebackRuleDto Regulars = new(Guid.Parse("6a1d0010-0001-4000-8000-000000000001"), "Regulars who stopped coming",
        14, 2, 56, 30, "Hi {firstName}, we haven't seen you for {daysInactive} days. Your spot in {gymName} is waiting, come say hi this week!",
        20, true);

    public static readonly ComebackResultsDto Results = new(new ComebackGroupResultDto(23, 10, 5, 0.43m), new ComebackGroupResultDto(6, 1, 1, 0.17m));
}
