namespace Core.Application.Common;

public sealed record Error(
    string Code,
    string Message,
    ErrorType Type,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Failure, null);

    public static Error Validation(
        string code,
        string message,
        IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
        new(code, message, ErrorType.Validation, fieldErrors);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound, null);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict, null);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized, null);

    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden, null);

    public static Error TooManyRequests(string code, string message) => new(code, message, ErrorType.TooManyRequests, null);

    public static Error ServiceUnavailable(string code, string message) => new(code, message, ErrorType.ServiceUnavailable, null);

    public static Error Failure(string code, string message) => new(code, message, ErrorType.Failure, null);
}
