using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Assistant;

internal static class EscalationMapping
{
    public static EscalationReason ToContract(EscalationCause reason) =>
        reason == EscalationCause.UserAsked ? EscalationReason.UserAsked : EscalationReason.LowConfidence;

    public static EscalationState ToDomain(EscalationStatus status) => status switch
    {
        EscalationStatus.Answered => EscalationState.Answered,
        EscalationStatus.Closed => EscalationState.Closed,
        _ => EscalationState.Open,
    };

    public static MemberRef MemberOf(EscalationStaffRow r) =>
        new(r.MemberId, GymMemberMapping.DisplayName(r.MemberFirstName, r.MemberLastName, r.MemberUsername), r.MemberAvatarUrl);

    public static string? AssigneeOf(EscalationStaffRow r)
    {
        var name = GymMemberMapping.DisplayName(r.AssigneeFirstName, r.AssigneeLastName, r.AssigneeUsername);
        return name.Length == 0 ? null : name;
    }

    public static EscalationRowDto ToRow(EscalationStaffRow r) => new(
        r.Id, AssistantMapping.ToContract(r.Status), ToContract(r.Reason), MemberOf(r), r.Question ?? string.Empty,
        r.CreatedAt, AssigneeOf(r), r.AnsweredAt);
}
