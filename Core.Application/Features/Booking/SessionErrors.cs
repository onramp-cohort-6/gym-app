using Core.Application.Common;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking;

internal static class SessionErrors
{
    /// <summary>Null when the session can still be changed or cancelled.</summary>
    public static Error? CheckEditable(Session session) => session.Status switch
    {
        SessionStatus.Cancelled => Error.Conflict("Session.AlreadyCancelled", "The session is already cancelled."),
        SessionStatus.Done => Error.Conflict("Session.NotEditable", "The session is finished."),
        _ => null,
    };
}
