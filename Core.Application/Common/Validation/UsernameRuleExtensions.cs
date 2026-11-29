using FluentValidation;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Common.Validation;

public static class UsernameRuleExtensions
{
    /// <summary>Format and length only (<c>Username.Invalid</c>); reserved names need the caller, so handlers check them via <see cref="UsernameChecks"/>.</summary>
    public static IRuleBuilderOptions<T, string?> MustBeValidUsername<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(v => v is null || UsernameRules.Validate(v, callerIsPlatformAdmin: true) is null)
            .WithMessage($"{UsernameRules.InvalidCode}: {UsernameRules.InvalidMessage}");
}

/// <summary>The handler-side username checks shared by every write path.</summary>
public static class UsernameChecks
{
    /// <summary>
    /// Reserved-name check for the caller, then uniqueness (excluding the user's own row).
    /// Success when the name is acceptable; otherwise 422 <c>Username.Reserved</c> or 409
    /// <c>Username.Taken</c> with up to three free suggestions.
    /// </summary>
    public static async Task<Result> EnsureAvailableAsync(
        IUserRepository userRepository, string username, bool callerIsPlatformAdmin,
        Guid? excludeUserId, CancellationToken cancellationToken)
    {
        var code = UsernameRules.Validate(username, callerIsPlatformAdmin);
        if (code is not null)
            return Result.Failure(Error.Validation(code, UsernameRules.MessageFor(code)));

        if (!await userRepository.IsUsernameTakenAsync(username, excludeUserId, cancellationToken))
            return Result.Success();

        var suggestions = await userRepository.GetFreeUsernameSuggestionsAsync(username, cancellationToken);
        return Result.Failure(Error.Conflict(UsernameRules.TakenCode, UsernameRules.TakenMessage(suggestions)));
    }
}
