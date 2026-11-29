using System.Text.Json;

namespace Core.Application.Common.Limits;

/// <summary>
/// Send limits the platform admin sets on the Integrations page (stored as plain text values in each
/// integration's <c>SettingsJson</c>). Empty or invalid values fall back to the defaults below, so a
/// fresh install behaves exactly as documented without any configuration.
/// </summary>
public sealed record EmailLimits(
    TimeSpan InviteCooldown,
    TimeSpan PasswordResetCooldown,
    TimeSpan VerificationCooldown,
    int MaxCodesPerHour)
{
    public static readonly EmailLimits Defaults = new(
        TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(60), 5);
}

/// <summary>SMS, WhatsApp and push limits. A zero cooldown means "no cooldown".</summary>
public sealed record MessagingLimits(
    TimeSpan SmsCooldown,
    TimeSpan WhatsAppCooldown,
    int MaxMessagesPerHour,
    TimeSpan PushCooldown)
{
    public static readonly MessagingLimits Defaults = new(
        TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60), 10, TimeSpan.Zero);
}

/// <summary>The ONE reader of the configurable limits (rule: feature code never reads integration rows itself).</summary>
public interface IChannelLimitsProvider
{
    Task<EmailLimits> GetEmailAsync(CancellationToken cancellationToken = default);
    Task<MessagingLimits> GetMessagingAsync(CancellationToken cancellationToken = default);
}

/// <summary>Parses the text values of an integration's SettingsJson into limits.</summary>
public static class ChannelLimitsParser
{
    public const int MaxMinutes = 24 * 60;
    public const int MaxSeconds = 24 * 60 * 60;
    public const int MaxPerHourCap = 1000;

    public static EmailLimits ParseEmail(string? settingsJson)
    {
        var values = Read(settingsJson);
        var d = EmailLimits.Defaults;
        return new EmailLimits(
            TimeSpan.FromMinutes(Number(values, "inviteCooldownMinutes", 0, MaxMinutes) ?? d.InviteCooldown.TotalMinutes),
            TimeSpan.FromMinutes(Number(values, "passwordResetCooldownMinutes", 0, MaxMinutes) ?? d.PasswordResetCooldown.TotalMinutes),
            TimeSpan.FromSeconds(Number(values, "verificationCooldownSeconds", 0, MaxSeconds) ?? d.VerificationCooldown.TotalSeconds),
            (int)(Number(values, "maxCodesPerHour", 1, MaxPerHourCap) ?? d.MaxCodesPerHour));
    }

    public static MessagingLimits ParseTwilio(string? settingsJson)
    {
        var values = Read(settingsJson);
        var d = MessagingLimits.Defaults;
        return d with
        {
            SmsCooldown = TimeSpan.FromSeconds(Number(values, "smsCooldownSeconds", 0, MaxSeconds) ?? d.SmsCooldown.TotalSeconds),
            WhatsAppCooldown = TimeSpan.FromSeconds(Number(values, "whatsappCooldownSeconds", 0, MaxSeconds) ?? d.WhatsAppCooldown.TotalSeconds),
            MaxMessagesPerHour = (int)(Number(values, "maxMessagesPerHour", 1, MaxPerHourCap) ?? d.MaxMessagesPerHour),
        };
    }

    public static TimeSpan ParsePushCooldown(string? settingsJson) =>
        TimeSpan.FromSeconds(Number(Read(settingsJson), "pushCooldownSeconds", 0, MaxSeconds)
            ?? MessagingLimits.Defaults.PushCooldown.TotalSeconds);

    private static Dictionary<string, string> Read(string? settingsJson)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(settingsJson))
            return result;
        try
        {
            using var doc = JsonDocument.Parse(settingsJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return result;
            foreach (var p in doc.RootElement.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.String && p.Value.GetString() is { } s)
                    result[p.Name] = s;
        }
        catch (JsonException)
        {
            // An unreadable value is never an error for a sender: the defaults apply.
        }
        return result;
    }

    /// <summary>A whole number inside [min, max], or null when absent, blank, not a number or out of range.</summary>
    private static double? Number(Dictionary<string, string> values, string key, int min, int max) =>
        values.TryGetValue(key, out var raw)
        && int.TryParse(raw.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n)
        && n >= min && n <= max
            ? n
            : null;
}
