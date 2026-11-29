using FluentValidation;

namespace Core.Application.Features.Changelog.Commands.CreateChangelogRelease;

public sealed class CreateChangelogReleaseCommandValidator : AbstractValidator<CreateChangelogReleaseCommand>
{
    public CreateChangelogReleaseCommandValidator()
    {
        RuleFor(x => x.Version)
            .NotEmpty().WithMessage("Version is required")
            .MaximumLength(20).WithMessage("Version must be at most 20 characters");

        RuleFor(x => x.ReleasedAt)
            .NotEqual(default(DateTimeOffset)).WithMessage("ReleasedAt is required");

        RuleFor(x => x.Entries)
            .NotEmpty().WithMessage("At least one entry is required");

        RuleForEach(x => x.Entries).ChildRules(entry =>
        {
            entry.RuleFor(e => e.Type).IsInEnum().WithMessage("Entry type must be a valid changelog category");
            entry.RuleFor(e => e.Description)
                .NotEmpty().WithMessage("Entry description is required")
                .MaximumLength(500).WithMessage("Entry description must be at most 500 characters");
        });
    }
}
