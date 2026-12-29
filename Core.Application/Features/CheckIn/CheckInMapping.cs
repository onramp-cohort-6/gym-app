using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.CheckIn.Contracts;
using Core.Application.Features.Gyms;

namespace Core.Application.Features.CheckIn;

internal static class CheckInMapping
{
    public static StaffCheckInDto ToStaffDto(StaffCheckInRecord r) => new(
        r.Id, r.UserId, GymMemberMapping.DisplayName(r.FirstName, r.LastName, r.Username), r.CheckedInAt, r.LocalDate,
        Enum.Parse<CheckInStatus>(r.Status.ToString()),
        r.RefusalReason is { } reason ? Enum.Parse<CheckInRefusalReason>(reason.ToString()) : null,
        Enum.Parse<CheckInMethod>(r.Method.ToString()), r.DistanceMeters,
        r.CorrectorFirstName is null && r.CorrectorLastName is null && r.CorrectorUsername is null
            ? null
            : GymMemberMapping.DisplayName(r.CorrectorFirstName, r.CorrectorLastName, r.CorrectorUsername),
        r.CorrectionReason);
}
