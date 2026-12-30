using Core.Application.Features.Ai.Chat;

namespace Core.Test.Infrastructure;

/// <summary>A chat model without a network: scripted answers by call number, and every request kept for the test to read.</summary>
public sealed class FakeChatModelClient : IChatModelClient
{
    public bool IsAvailable { get; set; } = true;

    public string Model => "fake-chat";

    /// <summary>The answer to call number <c>n</c> (from 1). The default is a short text of 100 and 20 tokens.</summary>
    public Func<ChatRequest, int, ChatResponse> Respond { get; set; } =
        (_, _) => ChatResponse.Text("Fake answer [1].", 100, 20, 0.0001m);

    public List<ChatRequest> Calls { get; } = [];

    public Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        int call;
        lock (Calls)
        {
            Calls.Add(request);
            call = Calls.Count;
        }

        return Task.FromResult(Respond(request, call));
    }
}
