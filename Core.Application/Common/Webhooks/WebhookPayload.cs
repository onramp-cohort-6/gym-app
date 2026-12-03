using System.Text;
using System.Text.Json;

namespace Core.Application.Common.Webhooks;

/// <summary>
/// Builds the JSON body of a webhook event. Envelope: <c>id</c> (the event id), <c>type</c>, <c>createdAt</c>
/// (ISO 8601 UTC — webhook bodies are for external systems, so they use the interchange format rather than the API's
/// <c>ddMMyyyy HH:mm:ss</c>), <c>workspaceId</c> and <c>data</c> (<c>entityType</c>, <c>entityId</c>, <c>action</c>,
/// <c>performedBy</c>, <c>details</c>). The body is capped; an oversized event keeps the envelope and loses
/// <c>details</c> (<c>truncated: true</c>).
/// </summary>
public static class WebhookPayload
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string Build(
        Guid eventId,
        string eventType,
        DateTimeOffset createdAt,
        Guid workspaceId,
        string entityType,
        Guid entityId,
        string action,
        Guid? performedBy,
        string? metadata,
        int maxBytes)
    {
        var full = Serialize(eventId, eventType, createdAt, workspaceId, entityType, entityId, action, performedBy, ParseDetails(metadata), false);
        if (Encoding.UTF8.GetByteCount(full) <= maxBytes)
            return full;
        return Serialize(eventId, eventType, createdAt, workspaceId, entityType, entityId, action, performedBy, null, true);
    }

    private static object? ParseDetails(string? metadata)
    {
        if (string.IsNullOrWhiteSpace(metadata)) return null;
        try { return JsonDocument.Parse(metadata).RootElement.Clone(); }
        catch (JsonException) { return metadata; }
    }

    private static string Serialize(Guid eventId, string eventType, DateTimeOffset createdAt, Guid workspaceId,
        string entityType, Guid entityId, string action, Guid? performedBy, object? details, bool truncated) =>
        JsonSerializer.Serialize(new
        {
            id = eventId,
            type = eventType,
            createdAt = createdAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
            workspaceId,
            data = new { entityType, entityId, action, performedBy, details, truncated },
        }, Json);
}
