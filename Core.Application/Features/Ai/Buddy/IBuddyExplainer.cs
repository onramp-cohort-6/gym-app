namespace Core.Application.Features.Ai.Buddy;

/// <summary>One side of a match as the explainer sees it: only what the member wrote in this gym.</summary>
public sealed record BuddyPerson(string Name, string? Goals, string? Level, string? PreferredTimes);

/// <summary>Both profiles and the factors the SQL step found, so the text can use them and not invent others.</summary>
public sealed record BuddyExplainRequest(BuddyPerson Member, BuddyPerson Buddy, IReadOnlyList<string> SharedFactors);

/// <summary>
/// The answer of one call. <paramref name="Text"/> is null when the call failed, and then <paramref name="Error"/> says why.
/// </summary>
public sealed record BuddyExplanationResponse(
    string? Text, int PromptTokens, int CompletionTokens, decimal CostUsd, string? TraceId, string? Error)
{
    public static BuddyExplanationResponse Failed(string error) => new(null, 0, 0, 0, null, error);
}

/// <summary>
/// Writes the "why you match" text of a buddy suggestion with a language model. A refused or broken call is a result, not an
/// exception, and the suggestion then gets a text built from the shared factors.
/// </summary>
public interface IBuddyExplainer
{
    /// <summary>False when no model is set up; nothing is called and nothing is logged then.</summary>
    bool IsAvailable { get; }

    /// <summary>The model the text comes from; stored on the usage row.</summary>
    string Model { get; }

    Task<BuddyExplanationResponse> ExplainAsync(BuddyExplainRequest request, CancellationToken cancellationToken = default);
}
