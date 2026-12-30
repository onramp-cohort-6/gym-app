using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Features.Ai.Usage;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class AiUsageRepository(CoreDbContext dbContext, ILogger<AiUsageRepository> logger) : IAiUsageRepository
{
    public async Task<IReadOnlyList<AiUsageRow>> ListAsync(
        Guid workspaceId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default)
    {
        try
        {
            // AiUsageLogs is gym scoped (the tenant filter applies); the explicit WorkspaceId keeps the query honest if the scope is ever bypassed.
            return await dbContext.AiUsageLogs.AsNoTracking()
                .Where(l => l.WorkspaceId == workspaceId && l.CreatedAt >= fromUtc && l.CreatedAt < toUtc)
                .Select(l => new AiUsageRow(l.CreatedAt, l.Feature, l.PromptTokens, l.CompletionTokens, l.CostUsd))
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(AiUsageRepository), nameof(ListAsync), workspaceId);
            throw;
        }
    }
}
