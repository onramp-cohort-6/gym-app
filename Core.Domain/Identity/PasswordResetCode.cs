using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// A one-time 6-digit code that lets someone who controls a user's mailbox choose a new password
/// without being signed in (S10 self-service reset). Stored hashed together with the user id,
/// checked only against the claimed user's newest row, burned after
/// <see cref="MaxAttempts"/> wrong guesses.
/// </summary>
public sealed class PasswordResetCode : AuditableEntity
{
    public const int MaxAttempts = 5;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string CodeHash { get; set; } = null!;

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public int FailedAttempts { get; set; }

    public bool IsConsumed => ConsumedAt.HasValue;
    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
}
