using Core.Application.Features.Ai.Chat;
using Core.Domain.Ai;
using Core.Infrastructure.Persistence;

namespace Core.Infrastructure.Ai;

/// <inheritdoc />
public sealed class AiUsageWriter(CoreDbContext dbContext) : IAiUsageWriter
{
    public async Task AddAsync(
        Guid workspaceId, Guid userId, AiUsageFeature feature, string model, int promptTokens, int completionTokens,
        decimal costUsd, int latencyMs, bool success, string? traceId = null)
    {
        dbContext.AiUsageLogs.Add(new AiUsageLog
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            UserId = userId,
            Feature = feature,
            Model = model,
            PromptTokens = promptTokens,
            CompletionTokens = completionTokens,
            CostUsd = costUsd,
            LatencyMs = latencyMs,
            Success = success,
            TraceId = traceId,
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await dbContext.SaveChangesAsync(CancellationToken.None);
    }
}
