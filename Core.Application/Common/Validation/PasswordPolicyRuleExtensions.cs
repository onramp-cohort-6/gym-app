using FluentValidation;
using Core.Application.Common.Options;

namespace Core.Application.Common.Validation;

/// <summary>
/// Shared new-password policy rules — every entry point that accepts a new password
/// (registration, user create, reset, invite acceptance, and the change-password flows)
/// applies this so a rejected password names each broken rule the same way everywhere.
/// Each broken rule produces its own failure whose message embeds a stable code
/// (<see cref="Errors.Password"/>) followed by the reason, e.g.
/// <c>"Password.NoDigit: Password must contain at least one digit"</c> — clients can
/// translate by code while plain-text consumers still see a readable message.
/// </summary>
public static class PasswordPolicyRuleExtensions
{
    public static IRuleBuilder<T, string> WithPasswordPolicy<T>(
        this IRuleBuilder<T, string> ruleBuilder, PasswordPolicyOptions policy)
    {
        ruleBuilder
            .MinimumLength(policy.MinLength)
            .WithMessage($"{Errors.Password.TooShort}: Password must be at least {policy.MinLength} characters");

        // PBKDF2 cost grows with input length; an unbounded password would be a cheap CPU-exhaustion lever.
        ruleBuilder
            .MaximumLength(256)
            .WithMessage("Password.TooLong: Password must be at most 256 characters");

        if (policy.RequireUppercase)
            ruleBuilder
                .Matches("[A-Z]")
                .WithMessage($"{Errors.Password.NoUppercase}: Password must contain at least one uppercase letter");

        if (policy.RequireLowercase)
            ruleBuilder
                .Matches("[a-z]")
                .WithMessage($"{Errors.Password.NoLowercase}: Password must contain at least one lowercase letter");

        if (policy.RequireDigit)
            ruleBuilder
                .Matches("[0-9]")
                .WithMessage($"{Errors.Password.NoDigit}: Password must contain at least one digit");

        if (policy.RequireSpecialChar)
            ruleBuilder
                .Matches(@"[^a-zA-Z0-9]")
                .WithMessage($"{Errors.Password.NoSpecial}: Password must contain at least one special character");

        return ruleBuilder;
    }
}
