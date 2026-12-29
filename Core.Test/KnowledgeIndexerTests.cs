using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Core.Test;

/// <summary>Indexing a knowledge document into chunks and vectors (#639), with a fake embedding model.</summary>
[Collection("Integration")]
public sealed class KnowledgeIndexerTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private readonly FakeEmbeddingClient _embeddings = new();

    private static string Words(int count) => string.Join(' ', Enumerable.Range(0, count).Select(i => $"w{i:000}"));

    private async Task<KnowledgeDocument> SeedDocumentAsync(string? content)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"kb-{Uid()}" };
        var author = new User { Id = Guid.NewGuid(), Email = $"kb-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        var document = new KnowledgeDocument
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Title = "Rules", SourceType = KnowledgeSource.Text,
            Content = content, Language = "en", CreatedByUserId = author.Id,
        };
        await using var db = SeedDb();
        db.AddRange(gym, author, document);
        await db.SaveChangesAsync();
        return document;
    }

    /// <summary>Runs the indexer with the tenant scope of <paramref name="gymId"/>.</summary>
    private async Task<Core.Application.Common.Result> IndexAsync(Guid documentId, Guid gymId)
    {
        await using var context = AsAnon();
        context.Get<ITenantScope>().UseWorkspace(gymId);
        var indexer = new KnowledgeIndexer(
            context.Get<IKnowledgeIndexRepository>(), _embeddings, NullLogger<KnowledgeIndexer>.Instance);
        return await indexer.IndexAsync(documentId);
    }

    private async Task<(KnowledgeDocument Document, List<KnowledgeChunk> Chunks, List<AiUsageLog> Usage)> ReadAsync(Guid documentId)
    {
        await using var db = SeedDb();
        var document = await db.KnowledgeDocuments.IgnoreQueryFilters().SingleAsync(d => d.Id == documentId);
        var chunks = await db.KnowledgeChunks.IgnoreQueryFilters().Where(c => c.DocumentId == documentId)
            .OrderBy(c => c.ChunkIndex).ToListAsync();
        var usage = await db.AiUsageLogs.IgnoreQueryFilters().Where(u => u.WorkspaceId == document.WorkspaceId).ToListAsync();
        return (document, chunks, usage);
    }

    private async Task SetContentAsync(Guid documentId, string content)
    {
        await using var db = SeedDb();
        await db.KnowledgeDocuments.IgnoreQueryFilters().Where(d => d.Id == documentId)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Content, content));
    }

    /// <summary>Chunks carry the document's gym, the document is Indexed and the call is logged with its cost.</summary>
    [Fact]
    public async Task Indexing_stores_chunks_and_logs_the_call()
    {
        var seeded = await SeedDocumentAsync(Words(990));

        var result = await IndexAsync(seeded.Id, seeded.WorkspaceId);

        Assert.True(result.IsSuccess);
        var (document, chunks, usage) = await ReadAsync(seeded.Id);
        Assert.Equal(KnowledgeStatus.Indexed, document.Status);
        Assert.NotNull(document.IndexedAt);
        Assert.Equal(64, document.ContentHash!.Length);
        Assert.Equal([0, 1, 2], chunks.Select(c => c.ChunkIndex));
        Assert.All(chunks, c => Assert.Equal((seeded.WorkspaceId, "fake-model"), (c.WorkspaceId, c.EmbeddingModel)));
        var call = Assert.Single(usage);
        Assert.Equal((AiUsageFeature.Embedding, "fake-model", 30, 0.000001m, true, (Guid?)null),
            (call.Feature, call.Model, call.PromptTokens, call.CostUsd, call.Success, call.UserId));
    }

    /// <summary>The same content is not embedded again; another model is.</summary>
    [Fact]
    public async Task Unchanged_content_is_skipped()
    {
        var seeded = await SeedDocumentAsync("The sauna opens at seven.");
        await IndexAsync(seeded.Id, seeded.WorkspaceId);

        Assert.True((await IndexAsync(seeded.Id, seeded.WorkspaceId)).IsSuccess);
        Assert.Single(_embeddings.Calls);

        _embeddings.Model = "other-model";
        await IndexAsync(seeded.Id, seeded.WorkspaceId);
        Assert.Equal(2, _embeddings.Calls.Count);
        Assert.Equal("other-model", Assert.Single((await ReadAsync(seeded.Id)).Chunks).EmbeddingModel);
    }

    /// <summary>Changed content replaces every old chunk.</summary>
    [Fact]
    public async Task Changed_content_replaces_the_chunks()
    {
        var seeded = await SeedDocumentAsync(Words(990));
        await IndexAsync(seeded.Id, seeded.WorkspaceId);
        await SetContentAsync(seeded.Id, "The sauna is closed.");

        await IndexAsync(seeded.Id, seeded.WorkspaceId);

        Assert.Equal("The sauna is closed.", Assert.Single((await ReadAsync(seeded.Id)).Chunks).Content);
    }

    /// <summary>A failure in the second batch leaves a Failed document and saves no chunk; a retry indexes it.</summary>
    [Fact]
    public async Task Failed_call_leaves_no_partial_chunks()
    {
        // Enough for two batches of embedding calls.
        var seeded = await SeedDocumentAsync(Words(435 * (KnowledgeIndexer.BatchSize + 5)));
        _embeddings.FailOnCall = 2;

        var result = await IndexAsync(seeded.Id, seeded.WorkspaceId);

        Assert.Equal("Knowledge.EmbeddingFailed", result.Error.Code);
        var (document, chunks, usage) = await ReadAsync(seeded.Id);
        Assert.Equal((KnowledgeStatus.Failed, (string?)null), (document.Status, document.ContentHash));
        Assert.Empty(chunks);
        Assert.Equal([false, true], usage.Select(u => u.Success).Order());

        Assert.True((await IndexAsync(seeded.Id, seeded.WorkspaceId)).IsSuccess);
        Assert.Equal(KnowledgeStatus.Indexed, (await ReadAsync(seeded.Id)).Document.Status);
    }

    /// <summary>A failed re-index keeps the earlier complete chunks on the Failed document.</summary>
    [Fact]
    public async Task Failed_reindex_keeps_the_old_chunks()
    {
        var seeded = await SeedDocumentAsync("The sauna opens at seven.");
        await IndexAsync(seeded.Id, seeded.WorkspaceId);
        await SetContentAsync(seeded.Id, "The sauna opens at eight.");
        _embeddings.FailOnCall = 2;

        await IndexAsync(seeded.Id, seeded.WorkspaceId);

        var (document, chunks, _) = await ReadAsync(seeded.Id);
        Assert.Equal(KnowledgeStatus.Failed, document.Status);
        Assert.Equal("The sauna opens at seven.", Assert.Single(chunks).Content);
    }

    /// <summary>An edit during the embedding call discards the vectors of the old text.</summary>
    [Fact]
    public async Task Edit_during_indexing_saves_nothing()
    {
        var seeded = await SeedDocumentAsync("The sauna opens at seven.");
        _embeddings.DuringCall = () => SetContentAsync(seeded.Id, "The sauna opens at eight.");

        var result = await IndexAsync(seeded.Id, seeded.WorkspaceId);

        Assert.Equal("Knowledge.ContentChanged", result.Error.Code);
        var (document, chunks, _) = await ReadAsync(seeded.Id);
        Assert.Equal(KnowledgeStatus.Draft, document.Status);
        Assert.Empty(chunks);
    }

    /// <summary>Another gym's document is not found and nothing is sent to the model.</summary>
    [Fact]
    public async Task Another_gyms_document_is_not_found()
    {
        var seeded = await SeedDocumentAsync("The sauna opens at seven.");
        var other = await SeedDocumentAsync("Other gym.");

        var result = await IndexAsync(seeded.Id, other.WorkspaceId);

        Assert.Equal("Knowledge.NotFound", result.Error.Code);
        Assert.Empty(_embeddings.Calls);
        Assert.Equal(KnowledgeStatus.Draft, (await ReadAsync(seeded.Id)).Document.Status);
    }

    /// <summary>A document without text is refused and keeps its status.</summary>
    [Fact]
    public async Task Document_without_text_is_refused()
    {
        var seeded = await SeedDocumentAsync(null);

        var result = await IndexAsync(seeded.Id, seeded.WorkspaceId);

        Assert.Equal("Knowledge.NoContent", result.Error.Code);
        Assert.Equal(KnowledgeStatus.Draft, (await ReadAsync(seeded.Id)).Document.Status);
    }
}
