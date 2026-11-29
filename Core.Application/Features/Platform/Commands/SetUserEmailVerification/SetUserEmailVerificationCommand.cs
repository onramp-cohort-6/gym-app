using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Commands.SetUserEmailVerification;

/// <summary>
/// Support override for a user's email (S9, D14): mark it verified, and/or replace it. Platform
/// admin always; a support user (outside a support session) only for members of an organisation
/// they were granted. Never acts on the platform admin's account unless the caller is the
/// platform admin. A replaced email is unverified (and gets a new code when email is active)
/// unless <c>MarkVerified</c> is true. Every use is logged with who did it.
/// </summary>
public sealed record SetUserEmailVerificationCommand(Guid UserId, string? Email, bool MarkVerified) : ICommand, IForbiddenInSupportSession;
