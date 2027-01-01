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

    /// <summary>The chat model of the assistant and the coach (any OpenRouter model id that supports tool calls).</summary>
    public string ChatModel { get; set; } = "openai/gpt-4o-mini";

    /// <summary>A chat call writes an answer and may wait on a tool round, so it gets more time than an embedding.</summary>
    public int ChatTimeoutSeconds { get; set; } = 60;
}
