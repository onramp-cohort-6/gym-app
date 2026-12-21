namespace Core.Api.Stubs;

/// <summary>
/// The route-specific error codes of a contract route (docs/gym/api-contract.md), written to the operation's
/// <c>x-error-codes</c> extension. Codes that apply everywhere (401, 403, <c>Feature.Disabled</c>,
/// <c>Validation.Failed</c>) are left out.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class StubErrorsAttribute(params string[] codes) : Attribute
{
    /// <summary>The codes, in contract order.</summary>
    public IReadOnlyList<string> Codes { get; } = codes;
}
