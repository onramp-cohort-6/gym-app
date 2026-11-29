namespace Core.Application.Common.Interfaces;

/// <summary>
/// Generates a fresh set of 8 single-use recovery codes, hashed at rest, added to the tracked
/// <c>RecoveryCode</c> set (caller owns <c>SaveChangesAsync</c>). Shared by MFA setup
/// confirmation and the explicit regenerate endpoint so the generation logic lives in one place.
/// </summary>
public interface IRecoveryCodeIssuer
{
    IReadOnlyList<string> IssueNewSet(Guid userId);
}
