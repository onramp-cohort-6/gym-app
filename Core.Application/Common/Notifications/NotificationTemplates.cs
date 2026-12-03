using System.Text.RegularExpressions;
using Core.Domain.Notifications;

namespace Core.Application.Common.Notifications;

/// <summary>
/// The message text of an external channel, one template per <see cref="NotificationType"/> with <c>{placeholder}</c>
/// substitution. Placeholders: <c>{title}</c>, <c>{body}</c>, <c>{link}</c>, <c>{type}</c>. Substitution is a single pass, so a
/// title or body that itself contains <c>{link}</c> is never expanded; unknown placeholders stay as written. A project overrides a
/// template through <c>NotificationOutbox:WhatsAppTemplates:&lt;Type&gt;</c> (see <see cref="Options.NotificationOutboxOptions"/>).
/// </summary>
public static partial class NotificationTemplates
{
    /// <summary>Twilio rejects a WhatsApp body over 1600 characters; stay well inside it.</summary>
    public const int MaxMessageLength = 1500;

    /// <summary>The built-in WhatsApp template of each type.</summary>
    public static string DefaultWhatsAppTemplate(NotificationType type) => type switch
    {
        NotificationType.Success => "Success: {title}\n\n{body}\n\n{link}",
        NotificationType.Warning => "Warning: {title}\n\n{body}\n\n{link}",
        NotificationType.Error => "Error: {title}\n\n{body}\n\n{link}",
        NotificationType.Announcement => "Announcement: {title}\n\n{body}\n\n{link}",
        _ => "{title}\n\n{body}\n\n{link}"
    };

    /// <summary>Renders the WhatsApp text of a notification.</summary>
    /// <param name="overrides">Per-type template overrides keyed by the <see cref="NotificationType"/> name (case-insensitive); may be null.</param>
    public static string RenderWhatsApp(
        NotificationType type, string title, string body, string? link, IReadOnlyDictionary<string, string>? overrides = null)
    {
        var template = DefaultWhatsAppTemplate(type);
        if (overrides is not null)
        {
            foreach (var (key, value) in overrides)
            {
                if (!string.IsNullOrWhiteSpace(value) && key.Equals(type.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    template = value;
                    break;
                }
            }
        }

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["title"] = title.Trim(),
            ["body"] = body.Trim(),
            ["link"] = link?.Trim() ?? string.Empty,
            ["type"] = type.ToString(),
        };
        var rendered = PlaceholderPattern().Replace(template, m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);

        // An empty placeholder (no link) leaves blank lines behind: tidy them.
        rendered = BlankRuns().Replace(rendered.Replace("\r\n", "\n"), "\n\n").Trim();
        return rendered.Length <= MaxMessageLength ? rendered : rendered[..(MaxMessageLength - 1)].TrimEnd() + "…";
    }

    [GeneratedRegex(@"\{([A-Za-z]+)\}")]
    private static partial Regex PlaceholderPattern();

    [GeneratedRegex(@"\n[ \t]*(\n[ \t]*)+")]
    private static partial Regex BlankRuns();
}
