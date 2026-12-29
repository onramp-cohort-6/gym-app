using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Core.Test;

/// <summary>Hybrid search over knowledge chunks (#640), with a fake embedding model.</summary>
[Collection("Integration")]
public sealed class KnowledgeSearchTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private readonly FakeEmbeddingClient _embeddings = new();

    /// <summary>Seeds one gym with one document per chunk, on a given vector axis.</summary>
    private async Task<Guid> SeedGymAsync(params (string Content, int Axis, KnowledgeStatus Status, string Model)[] chunks)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"kbs-{Uid()}" };
        var author = new User { Id = Guid.NewGuid(), Email = $"kbs-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var db = SeedDb();
        db.AddRange(gym, author);
        foreach (var chunk in chunks)
        {
            var document = new KnowledgeDocument
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, Title = "Rules", SourceType = KnowledgeSource.Text,
                Content = chunk.Content, Language = "en", Status = chunk.Status, CreatedByUserId = author.Id,
            };
            db.AddRange(document, new KnowledgeChunk
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, DocumentId = document.Id, Content = chunk.Content,
                TokenCount = 10, Embedding = FakeEmbeddingClient.Axis(chunk.Axis), EmbeddingModel = chunk.Model,
            });
        }

        await db.SaveChangesAsync();
        return gym.Id;
    }

    private static (string, int, KnowledgeStatus, string) Chunk(
        string content, int axis = 1, KnowledgeStatus status = KnowledgeStatus.Indexed, string model = "fake-model") =>
        (content, axis, status, model);

    /// <summary>Asks a question whose vector lies on <paramref name="axis"/>, in the scope of <paramref name="gymId"/>.</summary>
    private async Task<Result<IReadOnlyList<KnowledgeMatch>>> SearchAsync(
        Guid? gymId, string query, int axis = 0, int limit = KnowledgeSearch.DefaultLimit)
    {
        _embeddings.VectorFor = _ => FakeEmbeddingClient.Axis(axis);
        await using var context = AsAnon();
        var tenant = context.Get<ITenantScope>();
        if (gymId is { } id)
            tenant.UseWorkspace(id);
        var search = new KnowledgeSearch(
            context.Get<IKnowledgeIndexRepository>(), _embeddings, tenant, NullLogger<KnowledgeSearch>.Instance);
        return await search.SearchAsync(query, limit);
    }

    /// <summary>Another gym's chunk is never returned for being close to the question's vector.</summary>
    [Fact]
    public async Task Vector_match_of_another_gym_is_not_returned()
    {
        var mine = await SeedGymAsync(Chunk("Lockers are free.", axis: 1));
        await SeedGymAsync(Chunk("Parking is behind the hall.", axis: 0));

        var result = await SearchAsync(mine, "zzz", axis: 0);

        Assert.Equal("Lockers are free.", Assert.Single(result.Value).Content);
    }

    /// <summary>Another gym's chunk is never returned for holding the question's words.</summary>
    [Fact]
    public async Task Text_match_of_another_gym_is_not_returned()
    {
        var mine = await SeedGymAsync(Chunk("Lockers are free."));
        await SeedGymAsync(Chunk("The sauna opens at seven."));

        var result = await SearchAsync(mine, "sauna opens");

        var match = Assert.Single(result.Value);
        Assert.Equal(("Lockers are free.", 0d), (match.Content, match.TextScore));
    }

    /// <summary>Chunks of another model or of a document that is not Indexed are left out.</summary>
    [Fact]
    public async Task Old_model_and_not_indexed_documents_are_excluded()
    {
        var gym = await SeedGymAsync(
            Chunk("sauna current"),
            Chunk("sauna old model", axis: 0, model: "old-model"),
            Chunk("sauna draft", axis: 0, status: KnowledgeStatus.Draft),
            Chunk("sauna indexing", axis: 0, status: KnowledgeStatus.Indexing),
            Chunk("sauna failed", axis: 0, status: KnowledgeStatus.Failed));

        var result = await SearchAsync(gym, "sauna");

        Assert.Equal("sauna current", Assert.Single(result.Value).Content);
    }

    /// <summary>The words of an English or Arabic question lift the right chunk over an equally close one.</summary>
    [Theory]
    [InlineData("What time does the sauna open?", "The sauna is open from seven.")]
    [InlineData("متى يفتح المسبح؟", "يفتح المسبح في الساعة السابعة.")]
    public async Task Question_finds_the_chunk_by_its_words(string question, string expected)
    {
        var gym = await SeedGymAsync(
            Chunk("Lockers are free."), Chunk("الخزائن مجانية."),
            Chunk("The sauna is open from seven."), Chunk("يفتح المسبح في الساعة السابعة."));

        var result = await SearchAsync(gym, question);

        var best = result.Value[0];
        Assert.Equal(expected, best.Content);
        Assert.InRange(best.TextScore, 0.000001, 1);
        Assert.True(best.Score > result.Value[1].Score);
    }

    /// <summary>A chunk close in meaning is found without sharing a word; scores add up and the limit holds.</summary>
    [Fact]
    public async Task Vector_similarity_ranks_and_the_limit_holds()
    {
        var gym = await SeedGymAsync(Chunk("Lockers are free.", axis: 1), Chunk("Parking is behind the hall.", axis: 0));

        var result = await SearchAsync(gym, "where do I leave my car", axis: 0, limit: 1);

        var match = Assert.Single(result.Value);
        Assert.Equal("Parking is behind the hall.", match.Content);
        Assert.Equal(1, match.VectorScore, 5);
        Assert.Equal(KnowledgeSearch.VectorWeight + KnowledgeSearch.TextWeight * match.TextScore, match.Score, 5);
    }

    /// <summary>The embedding call is logged for the gym, a failed one too.</summary>
    [Fact]
    public async Task The_embedding_call_is_logged()
    {
        var gym = await SeedGymAsync(Chunk("Lockers are free."));
        await SearchAsync(gym, "lockers");
        _embeddings.FailOnCall = 2;

        var failed = await SearchAsync(gym, "lockers");

        Assert.Equal("Knowledge.EmbeddingFailed", failed.Error.Code);
        await using var db = SeedDb();
        var calls = await db.AiUsageLogs.IgnoreQueryFilters().Where(u => u.WorkspaceId == gym).ToListAsync();
        Assert.All(calls, c => Assert.Equal((AiUsageFeature.Embedding, "fake-model"), (c.Feature, c.Model)));
        Assert.Equal([false, true], calls.Select(c => c.Success).Order());
    }

    /// <summary>With no gym in scope, or no question, nothing is returned and nothing is sent to the model.</summary>
    [Fact]
    public async Task No_gym_or_no_question_finds_nothing()
    {
        var gym = await SeedGymAsync(Chunk("Lockers are free."));

        var noGym = await SearchAsync(null, "lockers");
        var blank = await SearchAsync(gym, "  ");

        Assert.Empty(noGym.Value);
        Assert.Equal("Knowledge.QueryRequired", blank.Error.Code);
        Assert.Empty(_embeddings.Calls);
    }
}
