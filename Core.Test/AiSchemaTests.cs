using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NpgsqlTypes;
using Core.Domain.Ai;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M11.0-B schema (ER v4.2, Module 11): knowledge base, assistant, escalations and AI usage on the real database:
/// round trips with an embedding, the generated search column, the gym filter and the delete rules.
/// </summary>
[Collection("Integration")]
public sealed class AiSchemaTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private readonly string _connectionString = pg.ConnectionString;

    private CoreDbContext Db(Guid? workspaceId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        if (workspaceId is { } id)
            scope.UseWorkspace(id);
        return new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(_connectionString).Options, scope);
    }

    private async Task<(Workspace Gym, User Member)> SeedGymAndMemberAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"ai-{Uid()}" };
        var member = new User { Id = Guid.NewGuid(), Email = $"ai-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        seed.Users.Add(member);
        await seed.SaveChangesAsync();
        return (gym, member);
    }

    private static float[] Vector()
    {
        var vector = new float[KnowledgeChunk.EmbeddingDimensions];
        (vector[0], vector[1], vector[2]) = (0.25f, -0.5f, 1f);
        return vector;
    }

    private sealed record Rows(
        KnowledgeDocument Document, KnowledgeChunk Chunk, AssistantConversation Conversation, AssistantMessage Message,
        AssistantCitation Citation, EscalationRequest Escalation, AiUsageLog Usage);

    /// <summary>Saves one row in each of the seven tables.</summary>
    private async Task<Rows> SeedAiRowsAsync(Guid gymId, Guid userId)
    {
        var now = DateTimeOffset.UtcNow;
        var document = new KnowledgeDocument
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Title = "Opening hours", SourceType = KnowledgeSource.Faq,
            Content = "The sauna opens at seven.", Language = "en", CreatedByUserId = userId,
        };
        var chunk = new KnowledgeChunk
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, DocumentId = document.Id, Content = "The sauna opens at seven.",
            TokenCount = 6, Embedding = Vector(), EmbeddingModel = "test-model",
        };
        var conversation = new AssistantConversation { Id = Guid.NewGuid(), WorkspaceId = gymId, UserId = userId, Title = "Sauna" };
        var message = new AssistantMessage
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, ConversationId = conversation.Id, Role = AssistantMessageRole.Assistant,
            Content = "At seven.", TopScore = 0.812345m, CreatedAt = now,
        };
        var question = new AssistantMessage
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, ConversationId = conversation.Id, Role = AssistantMessageRole.User,
            Content = "When does the sauna open?", CreatedAt = now.AddSeconds(-1),
        };
        var citation = new AssistantCitation
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, MessageId = message.Id, ChunkId = chunk.Id, Rank = 1, Score = 0.812345m,
        };
        var escalation = new EscalationRequest
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, ConversationId = conversation.Id, RequestedByUserId = userId,
            QuestionMessageId = question.Id, Reason = EscalationCause.UserAsked,
        };
        var usage = new AiUsageLog
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Feature = AiUsageFeature.Embedding, Model = "test-model",
            PromptTokens = 6, CostUsd = 0.00000012m, Success = true, CreatedAt = now,
        };
        await using var db = Db(gymId);
        db.AddRange(document, chunk, conversation, question, message, citation, escalation, usage);
        await db.SaveChangesAsync();
        return new(document, chunk, conversation, message, citation, escalation, usage);
    }

    private async Task AssertRefusedAsync(Guid gymId, object row)
    {
        await using var db = Db(gymId);
        db.Add(row);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    /// <summary>Each of the seven tables saves and reads back, the embedding and the small amounts unchanged.</summary>
    [Fact]
    public async Task Every_table_saves_and_reads_back()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var rows = await SeedAiRowsAsync(gym.Id, member.Id);

        await using var read = Db(gym.Id);
        var document = await read.KnowledgeDocuments.SingleAsync(x => x.Id == rows.Document.Id);
        Assert.Equal((KnowledgeSource.Faq, KnowledgeStatus.Draft), (document.SourceType, document.Status));
        var chunk = await read.KnowledgeChunks.SingleAsync(x => x.Id == rows.Chunk.Id);
        Assert.Equal(Vector(), chunk.Embedding);
        var conversation = await read.AssistantConversations.SingleAsync(x => x.Id == rows.Conversation.Id);
        Assert.Equal(AssistantThreadStatus.Open, conversation.Status);
        var message = await read.AssistantMessages.SingleAsync(x => x.Id == rows.Message.Id);
        Assert.Equal((AssistantMessageRole.Assistant, 0.812345m), (message.Role, message.TopScore));
        var citation = await read.AssistantCitations.SingleAsync(x => x.Id == rows.Citation.Id);
        Assert.Equal((1, 0.812345m), (citation.Rank, citation.Score));
        var escalation = await read.EscalationRequests.SingleAsync(x => x.Id == rows.Escalation.Id);
        Assert.Equal((EscalationCause.UserAsked, EscalationState.Open), (escalation.Reason, escalation.Status));
        Assert.Equal(rows.Escalation.QuestionMessageId, escalation.QuestionMessageId);
        var usage = await read.AiUsageLogs.SingleAsync(x => x.Id == rows.Usage.Id);
        Assert.Equal((AiUsageFeature.Embedding, 0.00000012m), (usage.Feature, usage.CostUsd));
    }

    /// <summary>The database fills <c>SearchText</c> from the chunk content, and a full-text query finds it.</summary>
    [Fact]
    public async Task Search_text_matches_a_word_of_the_content()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var rows = await SeedAiRowsAsync(gym.Id, member.Id);

        await using var read = Db(gym.Id);
        IQueryable<KnowledgeChunk> Matching(string word) => read.KnowledgeChunks.Where(x =>
            EF.Property<NpgsqlTsVector>(x, "SearchText").Matches(EF.Functions.PlainToTsQuery("simple", word)));

        Assert.Equal(rows.Chunk.Id, (await Matching("SAUNA").SingleAsync()).Id);
        Assert.Empty(await Matching("pool").ToListAsync());
    }

    /// <summary>Another gym's rows, and every row when no gym is set, are hidden in all seven tables.</summary>
    [Fact]
    public async Task Another_gym_and_no_gym_see_nothing()
    {
        var (gymA, member) = await SeedGymAndMemberAsync();
        var (gymB, _) = await SeedGymAndMemberAsync();
        await SeedAiRowsAsync(gymA.Id, member.Id);

        foreach (var workspaceId in new Guid?[] { gymB.Id, null })
        {
            await using var db = Db(workspaceId);
            Assert.False(await db.KnowledgeDocuments.AnyAsync());
            Assert.False(await db.KnowledgeChunks.AnyAsync());
            Assert.False(await db.AssistantConversations.AnyAsync());
            Assert.False(await db.AssistantMessages.AnyAsync());
            Assert.False(await db.AssistantCitations.AnyAsync());
            Assert.False(await db.EscalationRequests.AnyAsync());
            Assert.False(await db.AiUsageLogs.AnyAsync());
        }
    }

    /// <summary>
    /// A conversation has one open escalation; a closed one does not block the next, which may be about the same question.
    /// </summary>
    [Fact]
    public async Task One_open_escalation_per_conversation()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var rows = await SeedAiRowsAsync(gym.Id, member.Id);

        EscalationRequest Next() => new()
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, ConversationId = rows.Conversation.Id,
            RequestedByUserId = member.Id, QuestionMessageId = rows.Escalation.QuestionMessageId,
            Reason = EscalationCause.LowConfidence,
        };

        await AssertRefusedAsync(gym.Id, Next());
        await using var db = Db(gym.Id);
        (await db.EscalationRequests.SingleAsync()).Status = EscalationState.Closed;
        await db.SaveChangesAsync();
        db.EscalationRequests.Add(Next());
        await db.SaveChangesAsync();
    }

    /// <summary>Deleting a document removes its chunks and the citations of them; the answer stays.</summary>
    [Fact]
    public async Task Deleting_a_document_removes_its_chunks_and_citations()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var rows = await SeedAiRowsAsync(gym.Id, member.Id);

        await using var db = Db(gym.Id);
        await db.KnowledgeDocuments.Where(x => x.Id == rows.Document.Id).ExecuteDeleteAsync();

        Assert.False(await db.KnowledgeChunks.AnyAsync());
        Assert.False(await db.AssistantCitations.AnyAsync());
        Assert.True(await db.AssistantMessages.AnyAsync());
    }
}
