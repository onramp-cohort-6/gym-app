using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Core.Application.Features.Ai.Chat;
using Microsoft.Extensions.Options;

namespace Core.Infrastructure.Ai;

/// <summary>
/// Chat with tool calls through OpenRouter's OpenAI-compatible endpoint. Errors name the status or the fault only, never the
/// key, the messages or the response body. Not run against the real service yet (no key at build time): the request and the
/// answer follow the documented chat completions format and are covered by tests with a fake HTTP handler.
/// </summary>
public sealed class OpenRouterChatClient(IHttpClientFactory httpClientFactory, IOptions<OpenRouterOptions> options) : IChatModelClient
{
    private readonly OpenRouterOptions _options = options.Value;

    public bool IsAvailable => !string.IsNullOrWhiteSpace(_options.ApiKey);

    public string Model => _options.ChatModel;

    public async Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
            return ChatResponse.Failed("OpenRouter:ApiKey is not set.");

        using var message = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl.TrimEnd('/')}/chat/completions")
        {
            Content = new StringContent(BuildBody(request).ToJsonString(), Encoding.UTF8, "application/json"),
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        try
        {
            using var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(_options.ChatTimeoutSeconds);
            using var response = await client.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var failure = response.StatusCode == HttpStatusCode.TooManyRequests ? ChatFailure.RateLimited : ChatFailure.Unavailable;
                return ChatResponse.Failed($"HTTP {(int)response.StatusCode}", failure);
            }

            return Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested
            && ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            return ChatResponse.Failed(ex.GetType().Name);
        }
    }

    public JsonObject BuildBody(ChatRequest request)
    {
        var messages = new JsonArray();
        foreach (var m in request.Messages)
        {
            var node = new JsonObject { ["role"] = m.Role.ToString().ToLowerInvariant(), ["content"] = m.Content };
            if (m.ToolCallId is not null)
                node["tool_call_id"] = m.ToolCallId;
            if (m.ToolCalls is { Count: > 0 })
            {
                node["tool_calls"] = new JsonArray(m.ToolCalls.Select(c => (JsonNode)new JsonObject
                {
                    ["id"] = c.Id,
                    ["type"] = "function",
                    ["function"] = new JsonObject { ["name"] = c.Name, ["arguments"] = c.ArgumentsJson },
                }).ToArray());
            }

            messages.Add(node);
        }

        var body = new JsonObject
        {
            ["model"] = Model,
            ["messages"] = messages,
            // Asks OpenRouter to report the cost with the token counts.
            ["usage"] = new JsonObject { ["include"] = true },
        };
        if (request.Temperature is { } temperature)
            body["temperature"] = temperature;
        if (request.MaxTokens is { } maxTokens)
            body["max_tokens"] = maxTokens;
        if (request.Tools is { Count: > 0 })
        {
            body["tools"] = new JsonArray(request.Tools.Select(t => (JsonNode)new JsonObject
            {
                ["type"] = "function",
                ["function"] = new JsonObject
                {
                    ["name"] = t.Name,
                    ["description"] = t.Description,
                    ["parameters"] = JsonNode.Parse(t.ParametersSchemaJson),
                },
            }).ToArray());
        }

        return body;
    }

    public static ChatResponse Parse(string json)
    {
        var root = JsonNode.Parse(json);
        var usage = root?["usage"];
        var prompt = usage?["prompt_tokens"]?.GetValue<int>() ?? 0;
        var completion = usage?["completion_tokens"]?.GetValue<int>() ?? 0;
        var cost = usage?["cost"]?.GetValue<decimal>() ?? 0;

        var choice = root?["choices"]?.AsArray().FirstOrDefault()?["message"];
        if (choice is null)
            return new ChatResponse(null, [], prompt, completion, cost, "The answer has no message.", ChatFailure.Unavailable);

        var calls = new List<ChatToolCall>();
        foreach (var call in choice["tool_calls"]?.AsArray() ?? [])
        {
            var name = call?["function"]?["name"]?.GetValue<string>();
            if (call is null || string.IsNullOrEmpty(name))
                continue;
            calls.Add(new ChatToolCall(
                call["id"]?.GetValue<string>() ?? Guid.NewGuid().ToString("N"), name,
                call["function"]?["arguments"]?.GetValue<string>() ?? "{}"));
        }

        return new ChatResponse(choice["content"]?.GetValue<string>(), calls, prompt, completion, cost, null, ChatFailure.None);
    }
}
