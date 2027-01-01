namespace Core.Application.Features.Ai.Chat;

/// <summary>Who wrote a message of a model conversation.</summary>
public enum ChatRole
{
    System,
    User,
    Assistant,
    Tool,
}

/// <summary>A tool the model asked to run. <see cref="ArgumentsJson"/> is whatever the model wrote: parse it defensively.</summary>
public sealed record ChatToolCall(string Id, string Name, string ArgumentsJson);

/// <summary>
/// One message sent to the model. An assistant message may carry <see cref="ToolCalls"/>; the answer to each call is a
/// <see cref="ChatRole.Tool"/> message with the same <see cref="ToolCallId"/>.
/// </summary>
public sealed record ChatMessage(
    ChatRole Role, string? Content, IReadOnlyList<ChatToolCall>? ToolCalls = null, string? ToolCallId = null)
{
    public static ChatMessage System(string content) => new(ChatRole.System, content);

    public static ChatMessage User(string content) => new(ChatRole.User, content);

    public static ChatMessage Assistant(string content) => new(ChatRole.Assistant, content);

    public static ChatMessage ToolResult(string toolCallId, string content) => new(ChatRole.Tool, content, null, toolCallId);
}

/// <summary>A tool offered to the model. <see cref="ParametersSchemaJson"/> is a JSON Schema object.</summary>
public sealed record ChatToolDefinition(string Name, string Description, string ParametersSchemaJson);

/// <summary>One call. Without <see cref="Tools"/> the model can only answer in text.</summary>
public sealed record ChatRequest(
    IReadOnlyList<ChatMessage> Messages,
    IReadOnlyList<ChatToolDefinition>? Tools = null,
    double? Temperature = null,
    int? MaxTokens = null);

/// <summary>Why a call failed, so a route can answer 429 or 503.</summary>
public enum ChatFailure
{
    None,

    /// <summary>The provider refused because of too many requests or a spent limit (HTTP 429).</summary>
    RateLimited,

    /// <summary>No model is set up, the provider is down or refused the call, or its answer is unusable.</summary>
    Unavailable,
}

/// <summary>
/// The answer of one call. <paramref name="Error"/> is null on success; it names the status or the fault only, never the key,
/// the messages or the provider's body. Tokens and cost are set whenever the provider reported them.
/// </summary>
public sealed record ChatResponse(
    string? Content,
    IReadOnlyList<ChatToolCall> ToolCalls,
    int PromptTokens,
    int CompletionTokens,
    decimal CostUsd,
    string? Error,
    ChatFailure Failure)
{
    public bool IsSuccess => Error is null;

    public static ChatResponse Text(string content, int promptTokens = 0, int completionTokens = 0, decimal costUsd = 0) =>
        new(content, [], promptTokens, completionTokens, costUsd, null, ChatFailure.None);

    public static ChatResponse Calls(
        IReadOnlyList<ChatToolCall> calls, int promptTokens = 0, int completionTokens = 0, decimal costUsd = 0) =>
        new(null, calls, promptTokens, completionTokens, costUsd, null, ChatFailure.None);

    public static ChatResponse Failed(string error, ChatFailure failure = ChatFailure.Unavailable) =>
        new(null, [], 0, 0, 0, error, failure);
}

/// <summary>
/// A chat model with tool calls (OpenRouter's OpenAI-compatible endpoint). A refused or broken call is a result, not an
/// exception. The assistant, the coach and later the buddy explainer all use this one client.
/// </summary>
public interface IChatModelClient
{
    /// <summary>False when no model is set up; nothing is called then.</summary>
    bool IsAvailable { get; }

    /// <summary>The model the answers come from; stored on the usage row.</summary>
    string Model { get; }

    Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken = default);
}
