using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Chat;

/// <summary>Writes the cost row of one model call (<c>AiUsageLogs</c>) in the gym of the current scope.</summary>
public interface IAiUsageWriter
{
    /// <summary>
    /// Saves a row at once, so the money is on record even when the caller later fails. Never takes the request's
    /// cancellation token: the provider has already billed the call.
    /// </summary>
    Task AddAsync(
        Guid workspaceId, Guid userId, AiUsageFeature feature, string model, int promptTokens, int completionTokens,
        decimal costUsd, int latencyMs, bool success, string? traceId = null);
}
