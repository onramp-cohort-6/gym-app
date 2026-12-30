using Core.Application.Features.Ai.Buddy;

namespace Core.Test.Infrastructure;

/// <summary>A chat model without a network: a fixed answer built from both profiles, or a failure on demand.</summary>
public sealed class FakeBuddyExplainer : IBuddyExplainer
{
    public bool IsAvailable { get; set; } = true;

    public string Model => "fake-chat";

    /// <summary>The number of the call (from 1) that fails; null for none.</summary>
    public int? FailOnCall { get; set; }

    public List<BuddyExplainRequest> Calls { get; } = [];

    public Task<BuddyExplanationResponse> ExplainAsync(BuddyExplainRequest request, CancellationToken cancellationToken = default)
    {
        int call;
        lock (Calls)
        {
            Calls.Add(request);
            call = Calls.Count;
        }

        if (call == FailOnCall)
            return Task.FromResult(BuddyExplanationResponse.Failed("HTTP 500"));

        return Task.FromResult(new BuddyExplanationResponse(
            $"{request.Member.Name} ({request.Member.Goals}) and {request.Buddy.Name} ({request.Buddy.Goals}) match.", 100, 20, 0.0001m, $"trace-{call}", null));
    }
}
