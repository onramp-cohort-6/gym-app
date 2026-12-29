using FluentValidation;

namespace Core.Application.Features.Ai.Usage.GetAiUsage;

public sealed class GetAiUsageQueryValidator : AbstractValidator<GetAiUsageQuery>
{
    /// <summary>Longest range one request may ask for; the rows are summed in memory.</summary>
    public const int MaxDays = 92;

    public GetAiUsageQueryValidator()
    {
        RuleFor(x => x.From).NotNull().WithMessage("'from' is required.");
        RuleFor(x => x.To).NotNull().WithMessage("'to' is required.");
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From!.Value)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("'from' must not be after 'to'.");
        RuleFor(x => x.To).Must((q, to) => to!.Value.DayNumber - q.From!.Value.DayNumber < MaxDays)
            .When(x => x.From is not null && x.To is not null && x.To >= x.From)
            .WithMessage($"The range can be at most {MaxDays} days.");
    }
}
