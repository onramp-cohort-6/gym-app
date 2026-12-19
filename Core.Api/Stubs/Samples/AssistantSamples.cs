using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>
/// M11 assistant sample data: Layla's conversations (<c>6a1d0011-0002-…</c>), messages (<c>6a1d0011-0003-…</c>) and
/// escalations (<c>6a1d0011-0004-…</c>). Citations point at the knowledge documents of the M11 knowledge base stubs (<c>6a1d0011-0001-…</c>).
/// </summary>
public static class AssistantSamples
{
    private static readonly Guid FreezePolicyId = Guid.Parse("6a1d0011-0001-4000-8000-000000000002");
    private static readonly Guid OpeningHoursId = Guid.Parse("6a1d0011-0001-4000-8000-000000000001");

    private static readonly CitationDto FreezeCitation = new(1, FreezePolicyId, "Membership freeze policy", KnowledgeSourceType.Policy,
        "Members on a 3-month plan or longer can freeze once per plan, for 7 to 30 days, at the front desk or in the app.");

    private static readonly CitationDto HoursCitation = new(1, OpeningHoursId, "Opening hours and holidays", KnowledgeSourceType.Policy,
        "Monday to Saturday 06:00 to 22:00, Sunday 08:00 to 14:00. On 25 December and 1 January the gym closes at 14:00.");

    private static AssistantMessageDto Message(int n, AssistantRole role, string content, int minutesAgo, IReadOnlyList<CitationDto>? citations = null,
        bool canEscalate = false) =>
        new(Guid.Parse($"6a1d0011-0003-4000-8000-{n:D12}"), role, content, Now.AddMinutes(-minutesAgo), citations ?? [], canEscalate);

    public static readonly Guid FreezeConversationId = Guid.Parse("6a1d0011-0002-4000-8000-000000000001");

    /// <summary>The freeze conversation, oldest first.</summary>
    public static readonly IReadOnlyList<AssistantMessageDto> FreezeMessages =
    [
        Message(1, AssistantRole.User, "Can I freeze my membership while I travel in January?", 50),
        Message(2, AssistantRole.Assistant,
            "Yes. On a 3-month plan or longer you can freeze once per plan, for 7 to 30 days [1]. Ask at the front desk or use Membership in the app.",
            49, [FreezeCitation]),
        Message(3, AssistantRole.User, "Does the freeze move my end date, and do I pay anything for it?", 45),
        Message(4, AssistantRole.Assistant,
            "Your end date moves by the number of frozen days [1]. I couldn't find whether a freeze has a fee, so staff can confirm that for you.",
            44, [FreezeCitation with { Snippet = "The plan's end date moves forward by the number of frozen days." }], canEscalate: true),
    ];

    public static readonly AssistantEscalationSummaryDto FreezeEscalation = new(Guid.Parse("6a1d0011-0004-4000-8000-000000000001"),
        EscalationStatus.Open, FreezeMessages[2].Content, Now.AddMinutes(-43), null);

    public static readonly IReadOnlyList<AssistantConversationDto> Conversations =
    [
        new(FreezeConversationId, "Freezing my membership", AssistantConversationStatus.Escalated, FreezeEscalation),
        new(Guid.Parse("6a1d0011-0002-4000-8000-000000000002"), "Holiday opening hours", AssistantConversationStatus.Open, null),
        new(Guid.Parse("6a1d0011-0002-4000-8000-000000000003"), "Parking near the gym", AssistantConversationStatus.Closed, null),
    ];

    public static readonly IReadOnlyList<AssistantConversationRowDto> Rows =
    [
        new(Conversations[0].Id, Conversations[0].Title, Conversations[0].Status, Now.AddMinutes(-43), "Your end date moves by the number of frozen days…"),
        new(Conversations[1].Id, Conversations[1].Title, Conversations[1].Status, Now.AddDays(-2), "On 25 December the gym closes at 14:00."),
        new(Conversations[2].Id, Conversations[2].Title, Conversations[2].Status, Now.AddDays(-12), "There is free street parking on Makdessi Street…"),
    ];

    public static AssistantConversationDto Conversation(Guid id) => Conversations.FirstOrDefault(c => c.Id == id) ?? Conversations[1] with { Id = id };

    /// <summary>The answer every <c>POST …/messages</c> stub returns.</summary>
    public static AssistantMessageDto Answer(string question) =>
        Message(99, AssistantRole.Assistant,
            "The gym is open Monday to Saturday 06:00 to 22:00 and Sunday 08:00 to 14:00. On 25 December it closes at 14:00 [1].",
            0, [HoursCitation]);

    public static readonly IReadOnlyList<EscalationDto> Escalations =
    [
        new(FreezeEscalation.Id, EscalationStatus.Open, EscalationReason.LowConfidence, Layla.Ref, FreezeEscalation.Question, FreezeEscalation.CreatedAt,
            null, null, "Hi Layla, a freeze is free of charge on plans of 3 months or longer. Your end date moves by the frozen days.",
            [.. FreezeMessages.Reverse()]),
        new(Guid.Parse("6a1d0011-0004-4000-8000-000000000002"), EscalationStatus.Answered, EscalationReason.UserAsked, Omar.Ref,
            "Can I bring a friend for a free trial session?", Now.AddDays(-3), Maya.DisplayName, Now.AddDays(-3).AddHours(2), null,
            [
                new(Guid.Parse("6a1d0011-0003-4000-8000-000000000012"), AssistantRole.Staff,
                    "Yes, one free guest visit per month. Bring your friend to the front desk with an ID.", Now.AddDays(-3).AddHours(2), [], false),
                new(Guid.Parse("6a1d0011-0003-4000-8000-000000000011"), AssistantRole.User, "Can I bring a friend for a free trial session?",
                    Now.AddDays(-3), [], false),
            ]),
        new(Guid.Parse("6a1d0011-0004-4000-8000-000000000003"), EscalationStatus.Closed, EscalationReason.LowConfidence, Sara.Ref,
            "هل يوجد مدرب سباحة؟", Now.AddDays(-8), Hadi.DisplayName, null, null, []),
    ];

    public static EscalationRowDto Row(EscalationDto e) =>
        new(e.Id, e.Status, e.Reason, e.Member, e.Question, e.CreatedAt, e.AssignedToName, e.AnsweredAt);

    public static EscalationDto Escalation(Guid id) => Escalations.FirstOrDefault(e => e.Id == id) ?? Escalations[0] with { Id = id };
}
