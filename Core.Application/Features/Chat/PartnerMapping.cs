using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Contract = Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Chat;

internal static class PartnerMapping
{
    public static string DisplayName(string? firstName, string? lastName, string? username)
    {
        var name = $"{firstName} {lastName}".Trim();
        return name.Length > 0 ? name : username ?? string.Empty;
    }

    /// <summary>The day a declined request lets the sender ask again, or null once the wait is over.</summary>
    public static DateTimeOffset? WaitEndsAt(DateTimeOffset? declinedAt, int waitDays, DateTimeOffset now)
        => declinedAt is { } at && at.AddDays(waitDays) > now ? at.AddDays(waitDays) : null;

    public static IReadOnlyList<Contract.PreferredTimeSlot> Slots(string? stored) => MyProfileMapping.ReadSlots(stored);

    public static bool FitsTime(IReadOnlyList<Contract.PreferredTimeSlot> slots, TimeOnly time)
        => slots.Any(s => s.From <= time && time < s.To);

    public static PartnerSearchRowDto ToRow(
        PartnerCandidateRow row, IReadOnlyList<Contract.PreferredTimeSlot> slots, IReadOnlyList<PartnerRequestLink> links, int waitDays, DateTimeOffset now)
    {
        var state = RequestState.None;
        DateTimeOffset? canRequestFrom = null;

        if (links.Any(l => l.Status == TrainTogetherStatus.Pending && l.RequesterUserId == row.UserId && l.ExpiresAt > now))
            state = RequestState.Received;
        else if (links.Any(l => l.Status == TrainTogetherStatus.Pending && l.TargetUserId == row.UserId && l.ExpiresAt > now))
            state = RequestState.Sent;
        else
        {
            var declinedAt = links.Where(l => l.Status == TrainTogetherStatus.Declined && l.TargetUserId == row.UserId).Max(l => l.RespondedAt);
            canRequestFrom = WaitEndsAt(declinedAt, waitDays, now);
            if (canRequestFrom is not null)
                state = RequestState.Waiting;
        }

        return new PartnerSearchRowDto(
            row.UserId, DisplayName(row.FirstName, row.LastName, row.Username), row.AvatarUrl, row.Goals,
            row.ExperienceLevel is { } level ? Enum.Parse<Contract.ExperienceLevel>(level.ToString()) : null,
            slots, state, canRequestFrom);
    }
}
