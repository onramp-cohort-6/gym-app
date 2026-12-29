using FluentValidation;

namespace Core.Application.Features.Gyms.Queries.ListDirectoryGyms;

public sealed class ListDirectoryGymsQueryValidator : AbstractValidator<ListDirectoryGymsQuery>
{
    public const int MaxTermLength = 100;

    public ListDirectoryGymsQueryValidator()
    {
        // PostgreSQL refuses a NUL character in text, which would turn a crafted query string into a 500.
        RuleFor(q => q.Search).MaximumLength(MaxTermLength).Must(HasNoNul).WithMessage("Search has a character that is not allowed.");
        RuleFor(q => q.Area).MaximumLength(MaxTermLength).Must(HasNoNul).WithMessage("Area has a character that is not allowed.");
    }

    private static bool HasNoNul(string? value) => value?.Contains('\0') != true;
}
