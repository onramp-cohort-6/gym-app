using Core.Application.Common;

namespace Core.Application.Features.Ai.Assistant;

/// <summary>Error codes of the assistant (docs/gym/error-codes.md).</summary>
public static class AssistantErrors
{
    public static readonly Error ConversationNotFound =
        Error.NotFound("Assistant.ConversationNotFound", "This conversation was not found.");

    /// <summary>503: no chat model is set up, or the provider is down or refused the call.</summary>
    public static readonly Error Unavailable =
        Error.ServiceUnavailable("Assistant.Unavailable", "The assistant is not available right now. Try again later.");

    /// <summary>429: the provider says there were too many calls.</summary>
    public static readonly Error RateLimited =
        Error.TooManyRequests("Assistant.RateLimited", "Try again in a minute.");
}
