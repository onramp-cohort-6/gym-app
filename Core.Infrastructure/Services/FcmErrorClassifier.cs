using System.Text.Json;
using Core.Application.Common.Notifications;

namespace Core.Infrastructure.Services;

/// <summary>
/// Turns a Firebase Cloud Messaging HTTP v1 error response into a <see cref="PushSendException"/> without
/// ever putting the raw response (which can echo the device token) into the message. Pure and unit-testable.
/// <para>
/// A token is invalid (the device gets pruned) when FCM answers <c>UNREGISTERED</c> (404), or <c>INVALID_ARGUMENT</c>
/// with a field violation on the token itself (a malformed token). Everything else is a send problem, not a token
/// problem: 401/403 (credentials or project), 429 (quota), 5xx (outage), or a 400 about the message payload.
/// </para>
/// </summary>
public static class FcmErrorClassifier
{
    public static PushSendException Classify(int httpStatus, string? responseBody)
    {
        var (status, errorCode, tokenViolation) = Parse(responseBody);

        var unregistered = string.Equals(errorCode, "UNREGISTERED", StringComparison.OrdinalIgnoreCase)
            || (httpStatus == 404 && string.Equals(status, "NOT_FOUND", StringComparison.OrdinalIgnoreCase));
        var malformedToken = string.Equals(status, "INVALID_ARGUMENT", StringComparison.OrdinalIgnoreCase) && tokenViolation;

        var code = errorCode ?? status;

        if (unregistered || malformedToken)
            return new PushSendException("Firebase rejected the device token as no longer valid.", isTokenInvalid: true, isTransient: false, httpStatus, code);

        var transient = httpStatus is 429 or 408 or 401 or 403 || httpStatus >= 500
            || string.Equals(status, "UNAVAILABLE", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "INTERNAL", StringComparison.OrdinalIgnoreCase)
            || string.Equals(errorCode, "QUOTA_EXCEEDED", StringComparison.OrdinalIgnoreCase);

        return new PushSendException($"Firebase returned {httpStatus}{(code is null ? string.Empty : " (" + code + ")")}.",
            isTokenInvalid: false, transient, httpStatus, code);
    }

    private static (string? Status, string? ErrorCode, bool TokenViolation) Parse(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return (null, null, false);
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("error", out var error) || error.ValueKind != JsonValueKind.Object)
                return (null, null, false);

            var status = error.TryGetProperty("status", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
            string? errorCode = null;
            var tokenViolation = false;

            if (error.TryGetProperty("details", out var details) && details.ValueKind == JsonValueKind.Array)
            {
                foreach (var d in details.EnumerateArray())
                {
                    if (d.ValueKind != JsonValueKind.Object) continue;
                    if (d.TryGetProperty("errorCode", out var ec) && ec.ValueKind == JsonValueKind.String)
                        errorCode ??= ec.GetString();
                    if (d.TryGetProperty("fieldViolations", out var fv) && fv.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var v in fv.EnumerateArray())
                        {
                            if (v.ValueKind == JsonValueKind.Object
                                && v.TryGetProperty("field", out var f) && f.ValueKind == JsonValueKind.String
                                && (f.GetString() ?? string.Empty).EndsWith("token", StringComparison.OrdinalIgnoreCase))
                                tokenViolation = true;
                        }
                    }
                }
            }

            return (status, errorCode, tokenViolation);
        }
        catch (JsonException)
        {
            return (null, null, false);
        }
    }
}
