namespace Core.Application.Common;

public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Unauthorized = 4,
    Forbidden = 5,
    TooManyRequests = 6,
    /// <summary>A service the request depends on (for example the AI provider) is down: 503.</summary>
    ServiceUnavailable = 7
}
