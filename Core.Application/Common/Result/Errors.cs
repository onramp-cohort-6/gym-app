namespace Core.Application.Common;

public static class Errors
{
    public static class General
    {
        public static readonly Error UnhandledException = Error.Failure(
            "General.UnhandledException",
            "An unexpected error occurred.");
    }

    public static class Validation
    {
        public static Error Failed(
            string message,
            IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
            Error.Validation(
            "Validation.Failed",
            message,
            fieldErrors);
    }

    /// <summary>
    /// Stable per-rule codes emitted by the shared password-policy validator
    /// (<c>PasswordPolicyRuleExtensions</c>). On the wire each field error reads
    /// <c>"{code}: {reason}"</c>, so clients can translate by code while plain-text
    /// consumers still see a readable message.
    /// </summary>
    public static class Password
    {
        public const string TooShort = "Password.TooShort";
        public const string NoUppercase = "Password.NoUppercase";
        public const string NoLowercase = "Password.NoLowercase";
        public const string NoDigit = "Password.NoDigit";
        public const string NoSpecial = "Password.NoSpecial";
    }
}
