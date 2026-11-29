using Core.Domain.Identity;

namespace Core.Application.Common.Authorization;

/// <summary>
/// One place that enforces a Managed organisation's allowed email domains on NEW members
/// (create user, add member, invite). A username-only user (no email) is exempt; an
/// organisation with no domains recorded accepts any email.
/// </summary>
public static class WorkspaceDomainGuard
{
    public static Result EnsureAllowed(Workspace workspace, string? email)
    {
        if (workspace.Kind != WorkspaceKind.Managed || workspace.AllowedDomains.Count == 0 || string.IsNullOrWhiteSpace(email))
            return Result.Success();

        return EmailDomainRules.Allows(workspace.AllowedDomains, email)
            ? Result.Success()
            : Result.Failure(Error.Forbidden(
                "Workspace.EmailDomainNotAllowed",
                "This organisation only accepts email addresses from its allowed domains."));
    }
}
