using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Reports.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>
/// M9 sample data: four report cases (<c>6a1d0009-0001-…</c>). The post and comment targets are the hidden samples of
/// the M7 stubs (<c>6a1d0007-…-031</c>), the messages are those of <see cref="ChatSamples"/>.
/// </summary>
public static class ReportSamples
{
    private static ReportDto Report(SampleMember by, ReportReason reason, string? details, string? copy, int hoursAgo) =>
        new(by.Ref, reason, details, copy, Now.AddHours(-hoursAgo));

    private static ModerationActionDto Action(ModerationActionType action, SampleMember by, string? note, int hoursAgo) =>
        new(action, by.DisplayName, note, Now.AddHours(-hoursAgo));

    public static readonly IReadOnlyList<ReportCaseDto> Cases =
    [
        new(Guid.Parse("6a1d0009-0001-4000-8000-000000000001"), ReportTargetType.Message, ReportCaseStatus.Open, 2, Now.AddHours(-5), Rami.Ref,
            new ReportPreviewDto("Anyone want cheap pre-workout? Message me, no questions asked.", null),
            new ReportContentDto("Anyone want cheap pre-workout? Message me, no questions asked.", null, null, ReportContentStatus.Visible),
            [
                Report(Sara, ReportReason.Spam, "Selling in the General channel again.", "Anyone want cheap pre-workout? Message me, no questions asked.", 5),
                Report(Omar, ReportReason.Inappropriate, null, "Anyone want cheap pre-workout? Message me, no questions asked.", 3),
            ],
            []),
        new(Guid.Parse("6a1d0009-0001-4000-8000-000000000002"), ReportTargetType.Message, ReportCaseStatus.InReview, 1, Now.AddDays(-1), Karim.Ref,
            new ReportPreviewDto("Why do you even bother coming, you never finish a set.", null),
            new ReportContentDto("Why do you even bother coming, you never finish a set.", null, null, ReportContentStatus.Visible),
            [Report(Layla, ReportReason.Harassment, "He keeps sending messages like this after I stopped replying.",
                "Why do you even bother coming, you never finish a set.", 26)],
            [Action(ModerationActionType.Note, Maya, "Asked Hadi to talk to Karim at the desk on Friday.", 20)]),
        new(Guid.Parse("6a1d0009-0001-4000-8000-000000000003"), ReportTargetType.Post, ReportCaseStatus.Resolved, 3, Now.AddDays(-3), Karim.Ref,
            new ReportPreviewDto("Selling supplements, DM me for prices", "https://cdn.example.com/media/6a1d0007-0009-4000-8000-000000000031.webp"),
            new ReportContentDto("Selling supplements, DM me for prices", "https://cdn.example.com/media/6a1d0007-0009-4000-8000-000000000031.webp",
                "https://cdn.example.com/media/6a1d0007-0009-4000-8000-000000000031-thumb.webp", ReportContentStatus.Hidden),
            [
                Report(Omar, ReportReason.Spam, null, "Selling supplements, DM me for prices", 72),
                Report(Nour, ReportReason.Spam, "إعلان تجاري", "Selling supplements, DM me for prices", 70),
                Report(Sara, ReportReason.Other, "Not what the feed is for.", "Selling supplements, DM me for prices", 66),
            ],
            [Action(ModerationActionType.HideContent, Maya, "Sales posts are against the house rules.", 48)]),
        new(Guid.Parse("6a1d0009-0001-4000-8000-000000000004"), ReportTargetType.Comment, ReportCaseStatus.Dismissed, 1, Now.AddDays(-6), Rami.Ref,
            new ReportPreviewDto("Off-topic link removed by staff", null),
            new ReportContentDto("Off-topic link removed by staff", null, null, ReportContentStatus.Hidden),
            [Report(Layla, ReportReason.Other, "Looks like a link to another gym.", "Off-topic link removed by staff", 144)],
            [Action(ModerationActionType.Dismiss, Hadi, "Already hidden from the moderation page.", 120)]),
    ];

    public static ReportCaseRowDto Row(ReportCaseDto c) =>
        new(c.Id, c.TargetType, c.Status, c.ReportCount, c.FirstReportedAt, c.ReportedUser, c.Preview);

    public static ReportCaseDto Case(Guid id) => Cases.FirstOrDefault(c => c.Id == id) ?? Cases[0] with { Id = id };
}
