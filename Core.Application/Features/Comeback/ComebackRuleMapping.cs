using Core.Application.Common;
using Core.Application.Features.Comeback.Contracts;
using Core.Domain.Comeback;

namespace Core.Application.Features.Comeback;

internal static class ComebackRuleMapping
{
    public static Error NotFound { get; } = Error.NotFound("Comeback.RuleNotFound", "Rule not found.");

    /// <summary>Null when the body is acceptable, else the 422 the contract names.</summary>
    public static Error? Check(SaveComebackRuleRequest r)
    {
        var problem =
            string.IsNullOrWhiteSpace(r.Name) || r.Name.Trim().Length > ComebackRule.NameMaxLength ? $"A name of at most {ComebackRule.NameMaxLength} characters is required."
            : string.IsNullOrWhiteSpace(r.MessageTemplate) || r.MessageTemplate.Trim().Length > ComebackRule.MessageMaxLength ? $"A message of at most {ComebackRule.MessageMaxLength} characters is required."
            : r.InactiveDays is < 1 or > 365 ? "Inactive days must be 1 to 365."
            : r.MinStreakWeeks is < 1 or > 52 ? "Streak weeks must be 1 to 52."
            : r.LookbackDays is < 1 or > 730 ? "Lookback days must be 1 to 730."
            : r.CooldownDays is < 0 or > 730 ? "Cooldown days must be 0 to 730."
            : r.HoldoutPercent is < 0 or > 100 ? "The holdout must be 0 to 100 percent."
            : null;
        return problem is null ? null : Error.Validation("Comeback.InvalidRule", problem);
    }

    public static void Apply(ComebackRule rule, SaveComebackRuleRequest r)
    {
        rule.Name = r.Name.Trim();
        rule.InactiveDays = r.InactiveDays;
        rule.MinStreakWeeks = r.MinStreakWeeks;
        rule.LookbackDays = r.LookbackDays;
        rule.CooldownDays = r.CooldownDays;
        rule.MessageTemplate = r.MessageTemplate.Trim();
        rule.HoldoutPercent = r.HoldoutPercent;
        rule.IsEnabled = r.IsEnabled;
    }

    public static ComebackRuleDto ToDto(ComebackRule r) => new(
        r.Id, r.Name, r.InactiveDays, r.MinStreakWeeks, r.LookbackDays, r.CooldownDays, r.MessageTemplate, r.HoldoutPercent, r.IsEnabled);
}
