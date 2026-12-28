namespace Core.Application.Features.Ai.Knowledge;

/// <summary>Turns texts into vectors with one embedding model. A refused or broken call is a result, not an exception.</summary>
public interface IEmbeddingClient
{
    /// <summary>The model the vectors come from; stored on every chunk.</summary>
    string Model { get; }

    Task<EmbeddingResponse> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}

/// <summary>
/// The answer of one call. <paramref name="Vectors"/> is null when the call failed, and then <paramref name="Error"/>
/// says why. Tokens and cost are set whenever the provider reported them, also for a refused answer.
/// </summary>
public sealed record EmbeddingResponse(IReadOnlyList<float[]>? Vectors, int PromptTokens, decimal CostUsd, string? Error)
{
    public static EmbeddingResponse Failed(string error, int promptTokens = 0, decimal costUsd = 0) =>
        new(null, promptTokens, costUsd, error);
}
