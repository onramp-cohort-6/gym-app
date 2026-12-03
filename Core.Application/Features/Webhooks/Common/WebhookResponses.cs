using Core.Domain.Webhooks;

namespace Core.Application.Features.Webhooks.Common;

/// <summary>An endpoint as listed to workspace admins. The secret is never part of it (only <c>SecretHint</c>).</summary>
public sealed record WebhookResponse(
    Guid Id,
    Guid WorkspaceId,
    string Name,
    string Url,
    IReadOnlyList<string> EventTypes,
    bool IsEnabled,
    string SecretHint,
    string? DisabledReason,
    int ConsecutiveFailures,
    DateTimeOffset? LastDeliveryAt,
    DateTimeOffset? LastSuccessAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt)
{
    public static WebhookResponse From(WebhookSubscription s) => new(
        s.Id, s.WorkspaceId, s.Name, s.Url, s.EventTypes.ToList(), s.IsEnabled, s.SecretHint, s.DisabledReason,
        s.ConsecutiveFailures, s.LastDeliveryAt, s.LastSuccessAt, s.CreatedAt, s.UpdatedAt);
}

/// <summary>Returned once, by create and rotate: the endpoint plus its plain signing secret. It cannot be read again.</summary>
public sealed record WebhookWithSecretResponse(WebhookResponse Webhook, string Secret);

public sealed record WebhookEventTypeResponse(string Key, string Title, string Description);

/// <summary>One delivery in the list; the payload and attempts are in <see cref="WebhookDeliveryDetailResponse"/>.</summary>
public sealed record WebhookDeliverySummaryResponse(
    Guid Id,
    Guid WebhookId,
    Guid EventId,
    string EventType,
    string Status,
    bool IsTest,
    int AttemptCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastAttemptAt,
    DateTimeOffset? NextAttemptAt,
    DateTimeOffset? CompletedAt,
    int? LastStatusCode,
    string? LastError,
    long? LastDurationMs)
{
    public static WebhookDeliverySummaryResponse From(WebhookDelivery d) => new(
        d.Id, d.WebhookSubscriptionId, d.EventId, d.EventType, d.Status.ToString(), d.IsTest, d.AttemptCount, d.CreatedAt,
        d.LastAttemptAt, d.NextAttemptAt, d.CompletedAt, d.LastStatusCode, d.LastError, d.LastDurationMs);
}

public sealed record WebhookDeliveryAttemptResponse(
    int AttemptNumber,
    DateTimeOffset AttemptedAt,
    long DurationMs,
    int? StatusCode,
    string? Error,
    string? ResponseSnippet);

public sealed record WebhookDeliveryDetailResponse(
    WebhookDeliverySummaryResponse Delivery,
    string Payload,
    IReadOnlyList<WebhookDeliveryAttemptResponse> Attempts)
{
    public static WebhookDeliveryDetailResponse From(WebhookDelivery d) => new(
        WebhookDeliverySummaryResponse.From(d),
        d.Payload,
        d.Attempts.OrderBy(a => a.AttemptNumber)
            .Select(a => new WebhookDeliveryAttemptResponse(a.AttemptNumber, a.AttemptedAt, a.DurationMs, a.StatusCode, a.Error, a.ResponseSnippet))
            .ToList());
}

public sealed record PagedWebhookDeliveriesResponse(List<WebhookDeliverySummaryResponse> Items, int Page, int PageSize, int TotalCount);
