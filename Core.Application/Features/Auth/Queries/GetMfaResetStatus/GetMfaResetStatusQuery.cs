using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Auth.Queries.GetMfaResetStatus;

/// <summary>
/// Public: where a self-service MFA reset stands, looked up by the cancel token from the email (sent in the body, never in a
/// URL the server logs). The token is the only key, so the answer reveals nothing about any other account; an unknown token is
/// 401 <c>MfaReset.InvalidToken</c>. Deliberately not capability-gated, like the cancel.
/// </summary>
public sealed record GetMfaResetStatusQuery(string? Token) : IQuery<MfaResetStatusResponse>;

/// <summary><c>Status</c> is <c>Pending</c>, <c>Processing</c>, <c>Completed</c> or <c>Cancelled</c>; <c>CanCancel</c> is true only while Pending.</summary>
public sealed record MfaResetStatusResponse(
    string Status,
    DateTimeOffset RequestedAt,
    DateTimeOffset CompletesAt,
    DateTimeOffset? ResolvedAt,
    bool CanCancel);
