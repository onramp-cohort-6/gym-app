namespace Core.Application.Common.Notifications;

/// <summary>
/// The push strategy's recipient is either one raw device token (the legacy single token on the MFA settings)
/// or <c>user:{id}</c>, meaning "every device this user registered".
/// </summary>
public static class PushRecipient
{
    private const string UserPrefix = "user:";

    public static string ForUser(Guid userId) => UserPrefix + userId.ToString("D");

    public static bool TryGetUserId(string recipient, out Guid userId)
    {
        userId = Guid.Empty;
        return recipient.StartsWith(UserPrefix, StringComparison.Ordinal)
            && Guid.TryParse(recipient.AsSpan(UserPrefix.Length), out userId);
    }

    /// <summary>Last six characters of a token, for display and logs. Never enough to use the token.</summary>
    public static string Hint(string token) => token.Length <= 6 ? "******" : "..." + token[^6..];
}
