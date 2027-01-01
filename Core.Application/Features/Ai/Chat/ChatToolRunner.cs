namespace Core.Application.Features.Ai.Chat;

/// <summary>What a tool loop used: the last response plus the tokens, cost and tool calls of every call in it.</summary>
public sealed record ChatToolRun(
    ChatResponse Final, int PromptTokens, int CompletionTokens, decimal CostUsd, int ModelCalls, int ToolCallsRun)
{
    public bool IsSuccess => Final.IsSuccess;
}

/// <summary>
/// The tool loop: ask the model, run the tools it asks for, give it the results, and repeat until it answers in text.
/// At most <c>maxToolCalls</c> tools run in all; when the budget is spent the model is called once more without tools, so
/// it has to answer. A call the budget has no room for is answered with a "limit reached" result, so every call id has a
/// reply as the protocol needs.
/// </summary>
public static class ChatToolRunner
{
    public const string LimitReachedResult = "{\"error\":\"The tool call limit is reached. Answer with what you have.\"}";

    public static async Task<ChatToolRun> RunAsync(
        IChatModelClient client,
        ChatRequest request,
        Func<ChatToolCall, CancellationToken, Task<string>> runTool,
        int maxToolCalls,
        CancellationToken cancellationToken = default)
    {
        var messages = request.Messages.ToList();
        int prompt = 0, completion = 0, calls = 0, toolsRun = 0;
        decimal cost = 0;

        // Every round either runs at least one tool or ends, so the loop is bounded by the budget plus the closing call.
        while (true)
        {
            var offerTools = toolsRun < maxToolCalls && request.Tools is { Count: > 0 };
            var response = await client.CompleteAsync(
                request with { Messages = messages, Tools = offerTools ? request.Tools : null }, cancellationToken);
            calls++;
            prompt += response.PromptTokens;
            completion += response.CompletionTokens;
            cost += response.CostUsd;

            if (!response.IsSuccess || response.ToolCalls.Count == 0 || !offerTools)
                return new ChatToolRun(response, prompt, completion, cost, calls, toolsRun);

            messages.Add(new ChatMessage(ChatRole.Assistant, response.Content, response.ToolCalls));
            foreach (var call in response.ToolCalls)
            {
                if (toolsRun >= maxToolCalls)
                {
                    messages.Add(ChatMessage.ToolResult(call.Id, LimitReachedResult));
                    continue;
                }

                toolsRun++;
                messages.Add(ChatMessage.ToolResult(call.Id, await runTool(call, cancellationToken)));
            }
        }
    }
}
