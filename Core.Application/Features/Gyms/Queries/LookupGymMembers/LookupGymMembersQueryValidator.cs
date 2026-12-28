using FluentValidation;

namespace Core.Application.Features.Gyms.Queries.LookupGymMembers;

public sealed class LookupGymMembersQueryValidator : AbstractValidator<LookupGymMembersQuery>
{
    public LookupGymMembersQueryValidator()
    {
        RuleFor(x => x.Search).Must(s => s is not null && s.Trim().Length >= 2).WithMessage("Search needs at least 2 characters.");
    }
}
