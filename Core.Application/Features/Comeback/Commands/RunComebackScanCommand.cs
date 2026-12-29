using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Comeback;
using Core.Domain.Jobs;

namespace Core.Application.Features.Comeback.Commands;

/// <summary>Body of the tracked <c>ComebackScan</c> job (daily): makes a case for every member a rule matches. Returns how many.</summary>
public sealed record RunComebackScanCommand : ICommand<int>;

public sealed class RunComebackScanCommandHandler(
    IComebackRepository comeback,
    ITenantScope tenantScope,
    IFeatureGate featureGate,
    IGymTimeZoneProvider timeZones,
    IJobExecutionContextAccessor executionContextAccessor) : IRequestHandler<RunComebackScanCommand, Result<int>>
{
    private const string Source = "ComebackScan";

    public async Task<Result<int>> Handle(RunComebackScanCommand request, CancellationToken cancellationToken)
    {
        var log = executionContextAccessor.Current;
        var gyms = await comeback.ListGymsWithRulesAsync(cancellationToken);
        int created = 0, returned = 0, done = 0;

        foreach (var gymId in gyms)
        {
            tenantScope.UseWorkspace(gymId);
            var zone = await timeZones.GetAsync(gymId, cancellationToken);
            if (!zone.IsSuccess)
                log.Log(JobLogLevel.Warning, $"Gym {gymId} skipped: {zone.Error.Code}.", new { gymId }, source: Source);
            else if (await featureGate.IsWorkspaceEnabledAsync(FeatureRegistry.Keys.GymComeback, gymId, cancellationToken))
            {
                returned += await comeback.ClosePendingReturnsAsync(cancellationToken);
                created += await ScanGymAsync(gymId, zone.Value!, cancellationToken);
            }

            log.ReportProgress(++done, gyms.Count, $"{done} of {gyms.Count} gyms");
        }

        log.Log(JobLogLevel.Information, $"Found {created} member(s) across {gyms.Count} gym(s); {returned} waiting case(s) closed as returned.",
            new { created, returned, gyms = gyms.Count }, source: Source);
        return Result<int>.Success(created);
    }

    private async Task<int> ScanGymAsync(Guid gymId, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var today = GymTime.Today(now, zone);

        // The rule that waits longest goes first: it is the more specific one for a member several rules match.
        var rules = (await comeback.ListRulesAsync(cancellationToken)).Where(r => r.IsEnabled)
            .OrderByDescending(r => r.InactiveDays).ThenBy(r => r.Id).ToList();
        if (rules.Count == 0)
            return 0;

        var members = await comeback.ListInactiveMembersAsync(gymId, today.AddDays(-rules.Min(r => r.InactiveDays)), cancellationToken);
        if (members.Count == 0)
            return 0;

        var userIds = members.Select(m => m.UserId).ToList();
        var from = members.Min(m => m.LastCheckIn).AddDays(-rules.Max(r => r.LookbackDays));
        var days = await comeback.ListCheckInDaysAsync(userIds, from, cancellationToken);
        var lastDetections = await comeback.ListLastDetectionsAsync(userIds, cancellationToken);

        var created = 0;
        foreach (var member in members)
        {
            var visits = days[member.UserId].ToList();
            var rule = rules.FirstOrDefault(r =>
                member.LastCheckIn <= today.AddDays(-r.InactiveDays)
                && ComebackStreak.Longest(visits, member.LastCheckIn, r.LookbackDays) >= r.MinStreakWeeks
                && !(lastDetections.TryGetValue(member.UserId, out var last) && last > now.AddDays(-r.CooldownDays)));
            if (rule is null)
                continue;

            if (await comeback.TryAddCaseAsync(new ComebackCase
                {
                    Id = Guid.NewGuid(), WorkspaceId = gymId, UserId = member.UserId, RuleId = rule.Id,
                    DetectedAt = now, LastCheckInDate = member.LastCheckIn,
                }, cancellationToken))
                created++;
        }

        return created;
    }
}
