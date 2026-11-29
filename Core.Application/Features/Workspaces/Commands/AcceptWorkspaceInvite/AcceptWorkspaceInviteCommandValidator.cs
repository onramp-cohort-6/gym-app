using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Common.Validation;

namespace Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;

public sealed class AcceptWorkspaceInviteCommandValidator : AbstractValidator<AcceptWorkspaceInviteCommand>
{
    public AcceptWorkspaceInviteCommandValidator(IOptions<PasswordPolicyOptions> passwordPolicy)
    {
        var policy = passwordPolicy.Value;

        RuleFor(x => x.RawToken).NotEmpty();

        // Password is only required for the "brand-new account" path — the handler ignores it
        // entirely when the email already has an account by acceptance time, so it's optional
        // here and validated conditionally instead of always-required.
        When(x => !string.IsNullOrEmpty(x.Password), () =>
        {
            RuleFor(x => x.Password!).WithPasswordPolicy(policy);
        });
    }
}
