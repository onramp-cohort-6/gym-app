namespace Core.Api.Idempotency;

/// <summary>
/// Marks a POST action whose repeat must change nothing (S0.11). <see cref="Middleware.IdempotencyMiddleware"/> reads it from
/// the endpoint metadata, so it follows the action from stub to real controller. Without the header the request just runs.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class IdempotentAttribute : Attribute
{
    /// <summary>The request header that carries the key.</summary>
    public const string HeaderName = "Idempotency-Key";
}
