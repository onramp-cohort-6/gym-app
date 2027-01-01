using System.Net;
using System.Text;
using System.Text.Json;
using Core.Application.Features.Ai.Chat;
using Core.Infrastructure.Ai;
using Core.Test.Infrastructure;
using Microsoft.Extensions.Options;
using Xunit;

namespace Core.Test;

/// <summary>
/// The shared chat client: the OpenRouter implementation against a fake HTTP handler, and the tool loop against a fake model.
/// No network, no Docker.
/// </summary>
public sealed class ChatModelClientTests
{
    private sealed class Handler(HttpStatusCode status, string body) : HttpMessageHandler, IHttpClientFactory
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? RequestBody { get; private set; }

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private static OpenRouterChatClient Client(Handler handler, string? apiKey = "test-key") =>
        new(handler, Options.Create(new OpenRouterOptions { ApiKey = apiKey, BaseUrl = "https://provider.test/v1/", ChatModel = "test/model" }));

    private const string ToolAnswer = """
        {"choices":[{"message":{"role":"assistant","content":null,"tool_calls":[
          {"id":"call_1","type":"function","function":{"name":"list_services","arguments":"{\"kind\":\"Class\"}"}}]}}],
         "usage":{"prompt_tokens":120,"completion_tokens":15,"cost":0.0002}}
        """;

    /// <summary>The request carries the model, the messages, the tools and the cost switch, with the key as a bearer token.</summary>
    [Fact]
    public async Task Request_has_model_messages_tools_and_the_key()
    {
        var handler = new Handler(HttpStatusCode.OK, ToolAnswer);
        var tools = new[] { new ChatToolDefinition("list_services", "Lists services.", """{"type":"object","properties":{}}""") };

        await Client(handler).CompleteAsync(new ChatRequest(
            [ChatMessage.System("Be brief."), ChatMessage.User("Hi"),
             new ChatMessage(ChatRole.Assistant, null, [new ChatToolCall("c0", "list_services", "{}")]), ChatMessage.ToolResult("c0", "[]")],
            tools, Temperature: 0, MaxTokens: 50));

        Assert.Equal("https://provider.test/v1/chat/completions", handler.Request!.RequestUri!.ToString());
        Assert.Equal("Bearer test-key", handler.Request.Headers.Authorization!.ToString());
        var body = JsonDocument.Parse(handler.RequestBody!).RootElement;
        Assert.Equal("test/model", body.GetProperty("model").GetString());
        Assert.True(body.GetProperty("usage").GetProperty("include").GetBoolean());
        Assert.Equal(50, body.GetProperty("max_tokens").GetInt32());
        var messages = body.GetProperty("messages");
        Assert.Equal(["system", "user", "assistant", "tool"], messages.EnumerateArray().Select(m => m.GetProperty("role").GetString()));
        Assert.Equal("c0", messages[2].GetProperty("tool_calls")[0].GetProperty("id").GetString());
        Assert.Equal("c0", messages[3].GetProperty("tool_call_id").GetString());
        var tool = body.GetProperty("tools")[0];
        Assert.Equal(("function", "list_services"), (tool.GetProperty("type").GetString(), tool.GetProperty("function").GetProperty("name").GetString()));
        Assert.Equal("object", tool.GetProperty("function").GetProperty("parameters").GetProperty("type").GetString());
    }

    /// <summary>A tool call answer is read with its id, name, arguments, tokens and cost.</summary>
    [Fact]
    public async Task Reads_tool_calls_tokens_and_cost()
    {
        var response = await Client(new Handler(HttpStatusCode.OK, ToolAnswer)).CompleteAsync(new ChatRequest([ChatMessage.User("Hi")]));

        Assert.True(response.IsSuccess);
        var call = Assert.Single(response.ToolCalls);
        Assert.Equal(("call_1", "list_services", """{"kind":"Class"}"""), (call.Id, call.Name, call.ArgumentsJson));
        Assert.Equal((120, 15, 0.0002m), (response.PromptTokens, response.CompletionTokens, response.CostUsd));
    }

    /// <summary>A text answer is read as content.</summary>
    [Fact]
    public async Task Reads_a_text_answer()
    {
        var json = """{"choices":[{"message":{"role":"assistant","content":"Hello [1]"}}],"usage":{"prompt_tokens":5,"completion_tokens":2}}""";

        var response = await Client(new Handler(HttpStatusCode.OK, json)).CompleteAsync(new ChatRequest([ChatMessage.User("Hi")]));

        Assert.Equal(("Hello [1]", 0), (response.Content, response.ToolCalls.Count));
        Assert.Equal(0m, response.CostUsd);
    }

    /// <summary>429 is "rate limited", every other failure is "unavailable", and the error names the status only.</summary>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, ChatFailure.RateLimited)]
    [InlineData(HttpStatusCode.InternalServerError, ChatFailure.Unavailable)]
    [InlineData(HttpStatusCode.Unauthorized, ChatFailure.Unavailable)]
    [InlineData(HttpStatusCode.PaymentRequired, ChatFailure.Unavailable)]
    public async Task Failed_status_is_classified(HttpStatusCode status, ChatFailure expected)
    {
        var response = await Client(new Handler(status, """{"error":{"message":"secret detail"}}""")).CompleteAsync(new ChatRequest([ChatMessage.User("Hi")]));

        Assert.False(response.IsSuccess);
        Assert.Equal(expected, response.Failure);
        Assert.Equal($"HTTP {(int)status}", response.Error);
    }

    /// <summary>No key means no call.</summary>
    [Fact]
    public async Task Without_a_key_nothing_is_called()
    {
        var handler = new Handler(HttpStatusCode.OK, ToolAnswer);
        var client = Client(handler, apiKey: " ");

        var response = await client.CompleteAsync(new ChatRequest([ChatMessage.User("Hi")]));

        Assert.False(client.IsAvailable);
        Assert.Equal(ChatFailure.Unavailable, response.Failure);
        Assert.Null(handler.Request);
    }

    /// <summary>A body that is not JSON fails the call without an exception.</summary>
    [Fact]
    public async Task Unreadable_body_is_a_failure()
    {
        var response = await Client(new Handler(HttpStatusCode.OK, "<html>")).CompleteAsync(new ChatRequest([ChatMessage.User("Hi")]));

        Assert.Equal((false, ChatFailure.Unavailable), (response.IsSuccess, response.Failure));
    }

    private static ChatResponse CallOf(string name, string id = "t") => ChatResponse.Calls([new ChatToolCall(id, name, "{}")], 10, 1, 0.001m);

    /// <summary>The loop runs the tool, gives its result back, and returns the final text with the summed usage.</summary>
    [Fact]
    public async Task Tool_loop_runs_tools_until_the_model_answers()
    {
        var fake = new FakeChatModelClient
        {
            Respond = (_, call) => call switch
            {
                1 => CallOf("a", "id1"),
                2 => CallOf("b", "id2"),
                _ => ChatResponse.Text("done", 10, 1, 0.001m),
            },
        };
        var ran = new List<string>();

        var run = await ChatToolRunner.RunAsync(
            fake, new ChatRequest([ChatMessage.User("go")], [new ChatToolDefinition("a", "A", "{}")]),
            (call, _) => { ran.Add(call.Name); return Task.FromResult($"result-{call.Name}"); }, maxToolCalls: 4);

        Assert.True(run.IsSuccess);
        Assert.Equal("done", run.Final.Content);
        Assert.Equal(["a", "b"], ran);
        Assert.Equal((3, 2, 30, 3, 0.003m), (run.ModelCalls, run.ToolCallsRun, run.PromptTokens, run.CompletionTokens, run.CostUsd));
        // The last request holds the assistant's calls and a result for each, in order.
        var last = fake.Calls[2].Messages;
        Assert.Equal([ChatRole.User, ChatRole.Assistant, ChatRole.Tool, ChatRole.Assistant, ChatRole.Tool], last.Select(m => m.Role));
        Assert.Equal(("id2", "result-b"), (last[4].ToolCallId, last[4].Content));
    }

    /// <summary>At most the budget of tools runs: a call over it gets a "limit reached" result and the model is asked once more without tools.</summary>
    [Fact]
    public async Task Tool_loop_never_runs_more_than_the_budget()
    {
        var fake = new FakeChatModelClient
        {
            // A model that never stops asking for tools, three at a time; without tools on offer it has to answer.
            Respond = (request, _) => request.Tools is { Count: > 0 }
                ? ChatResponse.Calls([new ChatToolCall("x1", "a", "{}"), new ChatToolCall("x2", "a", "{}"), new ChatToolCall("x3", "a", "{}")])
                : ChatResponse.Text("final"),
        };
        var ran = 0;

        var run = await ChatToolRunner.RunAsync(
            fake, new ChatRequest([ChatMessage.User("go")], [new ChatToolDefinition("a", "A", "{}")]),
            (_, _) => { ran++; return Task.FromResult("ok"); }, maxToolCalls: 4);

        Assert.Equal("final", run.Final.Content);
        Assert.Equal((4, 4), (ran, run.ToolCallsRun));
        // Round 1: 3 tools, round 2: 1 tool and 2 refused, then the closing call has no tools.
        Assert.Equal(3, fake.Calls.Count);
        Assert.Null(fake.Calls[2].Tools);
        Assert.Equal(2, fake.Calls[2].Messages.Count(m => m.Content == ChatToolRunner.LimitReachedResult));
    }

    /// <summary>A failed call ends the loop at once and keeps what the earlier calls cost.</summary>
    [Fact]
    public async Task Tool_loop_stops_on_a_failure()
    {
        var fake = new FakeChatModelClient
        {
            Respond = (_, call) => call == 1 ? CallOf("a") : ChatResponse.Failed("HTTP 503"),
        };

        var run = await ChatToolRunner.RunAsync(
            fake, new ChatRequest([ChatMessage.User("go")], [new ChatToolDefinition("a", "A", "{}")]),
            (_, _) => Task.FromResult("ok"), maxToolCalls: 4);

        Assert.False(run.IsSuccess);
        Assert.Equal((2, 10, 0.001m), (run.ModelCalls, run.PromptTokens, run.CostUsd));
    }
}
