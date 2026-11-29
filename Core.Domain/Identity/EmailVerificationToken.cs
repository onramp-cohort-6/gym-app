using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class EmailVerificationToken : AuditableEntity
{
    /// <summary>Wrong-code tries allowed before a one-time code is burned and a new one must be requested.</summary>
    public const int MaxCodeAttempts = 5;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string TokenHash { get; set; } = null!;

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }

    /// <summary>
    /// True for the short numeric code sent in the one-time-code email (S9); false for the legacy
    /// long link token. A code is only ever checked against the signed-in user's own latest row
    /// (never looked up by hash alone, so it cannot be guessed across users) and is counted.
    /// </summary>
    public bool IsCode { get; set; }

    /// <summary>Wrong guesses against this code; at <see cref="MaxCodeAttempts"/> the code is dead.</summary>
    public int FailedAttempts { get; set; }

    public bool IsConsumed => ConsumedAt.HasValue;
    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
}
