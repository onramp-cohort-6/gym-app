using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;

namespace Core.Test.Infrastructure;

/// <summary>An embedding model without a network: one vector per text, and failures or side effects on demand.</summary>
public sealed class FakeEmbeddingClient : IEmbeddingClient
{
    public string Model { get; set; } = "fake-model";

    /// <summary>The number of the call (from 1) that fails; null for none.</summary>
    public int? FailOnCall { get; set; }

    /// <summary>Runs while a call is "in flight".</summary>
    public Func<Task>? DuringCall { get; set; }

    public List<IReadOnlyList<string>> Calls { get; } = [];

    public async Task<EmbeddingResponse> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        Calls.Add(texts);
        if (DuringCall is not null)
            await DuringCall();
        if (Calls.Count == FailOnCall)
            return EmbeddingResponse.Failed("HTTP 500");

        var vectors = texts.Select(_ =>
        {
            var vector = new float[KnowledgeChunk.EmbeddingDimensions];
            vector[0] = 1;
            return vector;
        }).ToList();
        return new EmbeddingResponse(vectors, texts.Count * 10, 0.000001m, null);
    }
}
