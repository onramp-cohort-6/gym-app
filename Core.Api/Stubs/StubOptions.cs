namespace Core.Api.Stubs;

/// <summary>
/// Section <c>Stubs</c> (S0.2, #64). While <see cref="Enabled"/> is false every <c>[Stub]</c> action answers 501
/// <c>Stub.Disabled</c>. Off in appsettings.json, on in Development only.
/// </summary>
public sealed class StubOptions
{
    /// <summary>True: stub actions return their sample data. False (default): they answer 501.</summary>
    public bool Enabled { get; init; }
}
