using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Common.Validation;

namespace Core.Application.Features.Users.Commands.CreateUser;

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator(IOptions<PasswordPolicyOptions> passwordPolicy)
    {
        var policy = passwordPolicy.Value;

        // S4b: the email may be left out only when a username is given (username-only user,
        // platform admin only — enforced in the handler). Whatever is supplied must be valid.
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required unless a username or an email name is given")
            .When(x => string.IsNullOrWhiteSpace(x.Username) && string.IsNullOrWhiteSpace(x.EmailName));
        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("A valid email is required")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Username).MustBeValidUsername();
        RuleFor(x => x.EmailName)
            .Matches(@"^[A-Za-z0-9._%+-]{1,64}$").WithMessage("The email name may only contain letters, digits and . _ % + -")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailName));

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required")
            .WithPasswordPolicy(policy);

        RuleFor(x => x.RoleId)
            .NotEmpty().WithMessage("RoleId is required");

        // A4: every created user must land in a workspace — workspaceId is mandatory.
        RuleFor(x => x.WorkspaceId)
            .NotEmpty().WithMessage("WorkspaceId is required");
    }
}
