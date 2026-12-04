using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.Users.Commands.BulkDeleteUsers;

/// <summary>
/// Deletes up to <see cref="MaxUsers"/> users in one request, with exactly the rules of the single delete (permission
/// <c>users.delete</c>, the caller may manage the account, never yourself, never the last active platform admin) applied to
/// each id. Every id gets its own result, so one refusal never blocks the others; the call itself succeeds whenever the
/// request was valid and the caller is known.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.Users)]
public sealed record BulkDeleteUsersCommand(List<Guid> UserIds) : ICommand<BulkDeleteUsersResponse>
{
    /// <summary>Most ids one request may carry.</summary>
    public const int MaxUsers = 100;
}

/// <summary>Outcome per requested id (duplicates collapsed, request order kept) and the totals.</summary>
public sealed record BulkDeleteUsersResponse(int Requested, int Deleted, int Failed, List<BulkDeleteUserResult> Results);

/// <summary>One id's outcome; <c>ErrorCode</c> and <c>Message</c> are set only when <c>Success</c> is false.</summary>
public sealed record BulkDeleteUserResult(Guid UserId, bool Success, string? ErrorCode, string? Message);
