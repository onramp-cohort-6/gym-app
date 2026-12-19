using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>M11 knowledge base samples: the gym documents the assistant answers from.</summary>
public static class KnowledgeSamples
{
    public static readonly KnowledgeDocumentDto OpeningHours = new(Guid.Parse("6a1d0011-0001-4000-8000-000000000001"), "Opening hours and holidays", KnowledgeSourceType.Policy, "en",
        "Monday to Saturday 06:00 to 23:00, Sunday 08:00 to 20:00. Closed on 25 December and 1 January.", null, KnowledgeDocumentStatus.Indexed, Now.AddDays(-6), 2);

    public static readonly KnowledgeDocumentDto FreezePolicy = new(Guid.Parse("6a1d0011-0001-4000-8000-000000000002"), "Membership freeze policy", KnowledgeSourceType.Policy, "en",
        "A 3-month or yearly membership can be frozen once, for up to 30 days, at the front desk. The end date moves by the frozen days.", null, KnowledgeDocumentStatus.Indexed, Now.AddDays(-6), 1);

    public static readonly KnowledgeDocumentDto ClassesFaq = new(Guid.Parse("6a1d0011-0001-4000-8000-000000000003"), "الأسئلة الشائعة عن الحصص", KnowledgeSourceType.Faq, "ar",
        "الحصص الجماعية مشمولة في الاشتراك السنوي. يمكن إلغاء الحجز قبل ١٢ ساعة من بداية الحصة.", null, KnowledgeDocumentStatus.Indexed, Now.AddDays(-3), 3);

    public static readonly KnowledgeDocumentDto HouseRules = new(Guid.Parse("6a1d0011-0001-4000-8000-000000000004"), "House rules (PDF)", KnowledgeSourceType.Upload, "en",
        null, Guid.Parse("6a1d0011-0009-4000-8000-000000000004"), KnowledgeDocumentStatus.Indexing, null, 0);

    public static readonly KnowledgeDocumentDto Parking = new(Guid.Parse("6a1d0011-0001-4000-8000-000000000005"), "Parking", KnowledgeSourceType.Text, "en",
        "Free parking for members in the building garage, level -2, for up to 2 hours.", null, KnowledgeDocumentStatus.Draft, null, 0);

    public static readonly IReadOnlyList<KnowledgeDocumentDto> Documents = [OpeningHours, FreezePolicy, ClassesFaq, HouseRules, Parking];

    public static KnowledgeDocumentRowDto Row(KnowledgeDocumentDto d) => new(d.Id, d.Title, d.SourceType, d.Language, d.Status, d.IndexedAt);

    public static readonly IReadOnlyList<KnowledgeSearchHitDto> Hits =
    [
        new(FreezePolicy.Id, FreezePolicy.Title, 0, FreezePolicy.Content!, 0.87),
        new(OpeningHours.Id, OpeningHours.Title, 0, OpeningHours.Content!, 0.41),
        new(ClassesFaq.Id, ClassesFaq.Title, 1, ClassesFaq.Content!, 0.33),
    ];
}
