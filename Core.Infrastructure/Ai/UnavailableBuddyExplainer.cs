using Core.Application.Features.Ai.Buddy;

namespace Core.Infrastructure.Ai;

/// <summary>
/// Stands in until a chat model is set up (the OpenRouter key and a chat client are a separate card): nothing is called, and every
/// suggestion gets the text built from its shared factors.
/// </summary>
public sealed class UnavailableBuddyExplainer : IBuddyExplainer
{
    public bool IsAvailable => false;

    public string Model => "none";

    public Task<BuddyExplanationResponse> ExplainAsync(BuddyExplainRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(BuddyExplanationResponse.Failed("No chat model is configured."));
}
