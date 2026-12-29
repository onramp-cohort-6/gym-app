namespace Core.Infrastructure.Ai;

/// <summary>Section <c>OpenRouter</c>. The key comes from the environment (<c>OpenRouter__ApiKey</c>), never from a file.</summary>
public sealed class OpenRouterOptions
{
    public const string SectionName = "OpenRouter";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1";

    /// <summary>Its vectors must have <c>KnowledgeChunk.EmbeddingDimensions</c> entries.</summary>
    public string EmbeddingModel { get; set; } = "baai/bge-m3";

    public int TimeoutSeconds { get; set; } = 30;
}
