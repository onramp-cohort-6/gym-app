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

    /// <summary>404: the escalation does not exist in this gym.</summary>
    public static readonly Error EscalationNotFound =
        Error.NotFound("Escalation.NotFound", "This escalation was not found.");

    /// <summary>409: someone already answered or closed it.</summary>
    public static readonly Error EscalationNotOpen =
        Error.Conflict("Escalation.NotOpen", "This escalation is no longer open.");

    /// <summary>409: the conversation already has an open escalation.</summary>
    public static readonly Error EscalationAlreadyOpen =
        Error.Conflict("Escalation.AlreadyOpen", "This question is already with the staff.");

    /// <summary>404: the message is not a question of the member in this conversation.</summary>
    public static readonly Error QuestionNotFound =
        Error.NotFound("Escalation.QuestionNotFound", "This question was not found in the conversation.");
}
