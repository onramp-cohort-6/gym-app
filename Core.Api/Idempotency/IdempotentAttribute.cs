namespace Core.Api.Idempotency;

/// <summary>
/// Marks a POST action whose repeat must change nothing (S0.11): check-in, booking, shop reservation, payment, points
/// adjustment. <see cref="Middleware.IdempotencyMiddleware"/> reads it from the endpoint metadata, so it works the same on
/// a stub and on the real action that replaces it. The client sends a UUID in the <c>Idempotency-Key</c> header; without
/// the header the request simply runs.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class IdempotentAttribute : Attribute
{
    /// <summary>The request header that carries the key.</summary>
    public const string HeaderName = "Idempotency-Key";
}
