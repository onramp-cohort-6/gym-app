using FluentValidation;

namespace Core.Application.Features.Changelog.Commands.AddChangelogEntry;

public sealed class AddChangelogEntryCommandValidator : AbstractValidator<AddChangelogEntryCommand>
{
    public AddChangelogEntryCommandValidator()
    {
        RuleFor(x => x.ChangelogReleaseId)
            .NotEmpty().WithMessage("ChangelogReleaseId is required");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Entry type must be a valid changelog category");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required")
            .MaximumLength(500).WithMessage("Description must be at most 500 characters");
    }
}
