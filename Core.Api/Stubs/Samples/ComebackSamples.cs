using Core.Application.Features.Comeback.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>M10 sample data: two rules (<c>6a1d0010-0001-…</c>), six cases (<c>6a1d0010-0002-…</c>) and one set of results.</summary>
public static class ComebackSamples
{
    public static readonly ComebackRuleDto Regulars = new(Guid.Parse("6a1d0010-0001-4000-8000-000000000001"), "Regulars who stopped coming",
        14, 2, 56, 30, "Hi {firstName}, we haven't seen you for {daysInactive} days. Your spot in {gymName} is waiting, come say hi this week!",
        20, true);

    public static readonly ComebackRuleDto LongAbsence = new(Guid.Parse("6a1d0010-0001-4000-8000-000000000002"), "Long absence",
        30, 1, 90, 60, "Hi {firstName}, it's been a while. Reply to this message and the front desk will help you restart.", 20, false);

    public static readonly IReadOnlyList<ComebackRuleDto> Rules = [Regulars, LongAbsence];

    private static ComebackCaseDto Case(int n, SampleMember member, int detectedDaysAgo, int inactive, ComebackCaseStatus status,
        StudyGroup? group = null, bool returned = false)
    {
        var detected = Now.AddDays(-detectedDaysAgo);
        var approved = group is null ? (DateTimeOffset?)null : detected.AddHours(20);
        return new ComebackCaseDto(Guid.Parse($"6a1d0010-0002-4000-8000-{n:D12}"), member.Ref, Regulars.Name, detected,
            Today.AddDays(-inactive), inactive, status, group, group is null ? null : Maya.DisplayName,
            approved, approved?.AddDays(14), returned);
    }

    public static readonly IReadOnlyList<ComebackCaseDto> Cases =
    [
        Case(1, Omar, 0, 15, ComebackCaseStatus.PendingApproval),
        Case(2, Sara, 1, 17, ComebackCaseStatus.PendingApproval),
        Case(3, Karim, 6, 21, ComebackCaseStatus.Tracking, StudyGroup.Treatment),
        Case(4, Nour, 9, 23, ComebackCaseStatus.Returned, StudyGroup.Treatment, returned: true),
        Case(5, Rami, 6, 20, ComebackCaseStatus.Tracking, StudyGroup.Holdout),
        Case(6, Layla, 30, 16, ComebackCaseStatus.Rejected),
    ];

    public static readonly ComebackResultsDto Results = new(new ComebackGroupResultDto(23, 10, 5, 0.43m), new ComebackGroupResultDto(6, 1, 1, 0.17m));
}
