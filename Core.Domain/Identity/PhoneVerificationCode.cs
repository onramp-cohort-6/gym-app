using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// One SMS confirmation code for a <see cref="PhoneNumber"/> (Phase 6). Same rules as the email verification code: 6 digits, stored
/// only as a hash, short expiry, a new code retires every open one of that number, and a wrong-guess limit burns the code.
/// </summary>
public sealed class PhoneVerificationCode : AuditableEntity
{
    /// <summary>Wrong-code tries allowed before a code is burned and a new one must be requested.</summary>
    public const int MaxCodeAttempts = 5;

    public Guid PhoneNumberId { get; set; }
    public PhoneNumber PhoneNumber { get; set; } = null!;

    /// <summary>Owner of the number; kept here so the hourly send cap can be counted without a join. Not a foreign key (the number cascades).</summary>
    public Guid UserId { get; set; }

    public string CodeHash { get; set; } = null!;

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }

    /// <summary>Wrong guesses against this code; at <see cref="MaxCodeAttempts"/> the code is dead.</summary>
    public int FailedAttempts { get; set; }

    public bool IsConsumed => ConsumedAt.HasValue;
    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
}
