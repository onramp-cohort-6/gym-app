using FluentValidation;

namespace Core.Application.Features.Social.Commands.AddComment;

public sealed class AddCommentCommandValidator : AbstractValidator<AddCommentCommand>
{
    public const int BodyMaxLength = 1000;

    public AddCommentCommandValidator()
    {
        RuleFor(x => x.Comment.Body)
            .Must(body => !string.IsNullOrWhiteSpace(body)).WithMessage("A comment needs some text.")
            .Must(body => body is null || body.Trim().Length <= BodyMaxLength)
            .WithMessage($"A comment must be at most {BodyMaxLength} characters.")
            .OverridePropertyName("Body");
        RuleFor(x => x.Comment.ParentCommentId)
            .Must(id => id is null || id != Guid.Empty).WithMessage("The parent comment is not valid.")
            .OverridePropertyName("ParentCommentId");
    }
}
