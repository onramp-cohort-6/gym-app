using Core.Application.Common;

namespace Core.Application.Features.Chat;

internal static class PartnerErrors
{
    public static readonly Error MemberNotFound = Error.NotFound("Member.NotFound", "Member not found.");
    public static readonly Error SelfRequest = Error.Validation("Partner.SelfRequest", "You cannot ask yourself to train together.");
    public static readonly Error NotLooking = Error.Conflict("Partner.NotLooking", "This member is not looking for a partner.");
    public static readonly Error AlreadyPartners = Error.Conflict("Partner.AlreadyPartners", "You already train together.");
    public static readonly Error RequestPending = Error.Conflict("Partner.RequestPending", "A request between you is already waiting for an answer.");

    public static readonly Error RequestNotFound = Error.NotFound("Partner.RequestNotFound", "Request not found.");
    public static readonly Error RequestNotPending = Error.Conflict("Partner.RequestNotPending", "This request is no longer waiting for an answer.");

    public static readonly Error PartnershipNotFound = Error.NotFound("Partner.PartnershipNotFound", "Partnership not found.");
    public static readonly Error AlreadyEnded = Error.Conflict("Partner.AlreadyEnded", "This partnership has already ended.");

    public static Error DeclineWaitActive(DateTimeOffset canRequestFrom) => Error.Conflict(
        "Partner.DeclineWaitActive", $"This member declined your request. You can ask again from {canRequestFrom:ddMMyyyy HH:mm} UTC.");
}
