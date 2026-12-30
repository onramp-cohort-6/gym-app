using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Social;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>
/// The demo feed (SB.A1, #650): 30 posts, 8 reels and 6 live stories across the three demo gyms, each with its own
/// <c>Ready</c> media asset. Runs after <see cref="DemoSeedBSeeder"/>. Ids are stable, so a second run adds nothing;
/// it only gives demo stories another 24 hours. Without media storage, or when an upload fails, no social row is
/// written and the reason is logged.
/// </summary>
public static class DemoSocialSeeder
{
    public static readonly TimeSpan StoryLifetime = TimeSpan.FromHours(24);

    private const string Author = "DemoSeed";

    // One row per gym, in the order of DemoIds.Gyms.
    private static readonly string[][] Posts =
    [
        [
            "New squat racks are in. Come and try them.", "Morning session done before sunrise.",
            "Form first, weight second.", "صباح النشاط! تمرين اليوم كان رائعاً.",
            "Deadlift day. Chalk up.", "Our coaches are on the floor all evening.",
            "Small steps every week add up.", "لا تنسوا شرب الماء أثناء التمرين.",
            "Stretching corner is open.", "Who is in for Saturday's HIIT?",
            "Fresh towels at the front desk.", "هدف هذا الأسبوع: ثلاث حصص على الأقل.",
            "Leg day. No excuses.", "Rest is part of the plan.",
            "Thanks for a great week, everyone.", "نراكم غداً في الصالة.",
        ],
        [
            "أهلاً بكم في نادي القمة.", "حصة المساء مع المدرب كانت قوية.",
            "الإحماء الجيد يحميك من الإصابات.", "جدول جديد للحصص هذا الأسبوع.",
            "خطوة صغيرة كل يوم تصنع الفرق.", "قسم الأوزان الحرة جاهز.",
            "تذكير: أعيدوا الأوزان إلى مكانها.", "شكراً لكل من حضر تحدي اليوم.",
        ],
        [
            "Slow flow this morning. | تمارين هادئة هذا الصباح.", "Mats are cleaned and ready.",
            "تنفّس، ثم ابدأ.", "Core class moves to the big room.",
            "يوم جديد وطاقة جديدة.", "See you at the studio. | نراكم في الاستوديو.",
        ],
    ];

    private static readonly string[][] Reels =
    [
        ["Kettlebell swing in slow motion.", "تمرين الضغط بالشكل الصحيح.", "Battle ropes, 30 seconds on.", "Box jump basics."],
        ["طريقة أداء القرفصاء.", "دقيقة من حصة اللياقة."],
        ["A calm cool-down. | تهدئة بعد التمرين.", "Balance drill of the day."],
    ];

    private static readonly string[][] Stories =
    [
        ["The floor is quiet right now.", "Evening class in one hour!", "حماس قبل التمرين."],
        ["الصالة مفتوحة الآن.", "حصة جديدة اليوم."],
        ["Studio is open. | الاستوديو مفتوح."],
    ];

    public static async Task<DemoSeedResult> RunAsync(
        CoreDbContext db, ITenantScope tenant, IMediaStorage storage, DateTimeOffset now, ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (!storage.IsAvailable)
        {
            logger.LogWarning("Demo social skipped: media storage is not configured (only the R2 provider stores media).");
            return new DemoSeedResult(0, 0);
        }

        using var _ = tenant.Bypass("demo social seed");

        var planned = await PlanAsync(db, now, cancellationToken);
        var ids = planned.Select(p => p.Post.Id).ToList();
        var stored = await db.Posts.IgnoreQueryFilters().Where(p => ids.Contains(p.Id)).ToListAsync(cancellationToken);
        var storedIds = stored.Select(p => p.Id).ToHashSet();
        var assetIds = planned.Select(p => p.Asset.Id).ToList();
        var storedAssetIds = (await db.MediaAssets.IgnoreQueryFilters().Where(a => assetIds.Contains(a.Id)).Select(a => a.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        var missing = planned.Where(p => !storedIds.Contains(p.Post.Id) && !storedAssetIds.Contains(p.Asset.Id)).ToList();

        // Every upload happens before the first row is added: a failed one leaves nothing half written.
        try
        {
            foreach (var (_, asset, file, poster) in missing)
            {
                asset.SizeBytes = file.Length;
                await storage.UploadAsync(asset.ObjectKey, file, asset.MimeType, cancellationToken);
                if (poster is not null)
                    await storage.UploadAsync(asset.ThumbnailKey!, poster, "image/png", cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Demo social skipped: a media upload failed; the next start tries again.");
            return new DemoSeedResult(0, stored.Count);
        }

        db.MediaAssets.AddRange(missing.Select(p => p.Asset));
        db.Posts.AddRange(missing.Select(p => p.Post));

        // Demo stories stay live. One that staff hid or deleted is left as it is.
        foreach (var story in stored.Where(p => p.Type == PostType.Story && p.Status is PostStatus.Published or PostStatus.Expired))
        {
            story.Status = PostStatus.Published;
            story.ExpiresAt = now + StoryLifetime;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo social: {Created} posts, reels and stories added.", missing.Count);
        return new DemoSeedResult(missing.Count, stored.Count);
    }

    private sealed record Planned(Post Post, MediaAsset Asset, byte[] File, byte[]? Poster);

    private static async Task<List<Planned>> PlanAsync(CoreDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var planned = new List<Planned>();
        for (var g = 0; g < DemoIds.Gyms.Count; g++)
        {
            var gym = DemoIds.Gyms[g];
            var gymId = DemoIds.GymId(gym);

            // The coach and a few members, never members 1 and 2: those accounts are for trying the app live.
            var wanted = Enumerable.Range(3, 8).Select(n => DemoIds.MemberEmail(gym, n))
                .Prepend(DemoIds.StaffEmail(gym, "coach")).Select(email => DemoIds.For($"user:{email}")).ToList();
            var active = (await db.WorkspaceMemberships.IgnoreQueryFilters()
                    .Where(m => m.WorkspaceId == gymId && m.Status == MembershipStatus.Active && wanted.Contains(m.UserId))
                    .Select(m => m.UserId).ToListAsync(cancellationToken))
                .ToHashSet();
            var authors = wanted.Where(active.Contains).ToList();
            if (authors.Count == 0)
                continue;

            void Plan(PostType type, string[] captions)
            {
                for (var i = 0; i < captions.Length; i++)
                {
                    var key = $"social:{gym.Slug}:{type}:{i}";
                    var assetId = DemoIds.For($"media:{key}");
                    var index = planned.Count;
                    var video = type == PostType.Reel;
                    var (width, height) = video ? (DemoMedia.ClipWidth, DemoMedia.ClipHeight)
                        : type == PostType.Story ? (360, 640) : (480, 600);
                    var createdAt = type == PostType.Story ? now.AddHours(-1 - i) : now.AddDays(-1 - i * 2).AddHours(-g - (int)type * 3);
                    var objectKey = $"media/{gymId}/{assetId}.{(video ? "mp4" : "png")}";
                    var author = authors[i % authors.Count];

                    var asset = new MediaAsset
                    {
                        Id = assetId, WorkspaceId = gymId, OwnerUserId = author, Status = MediaStatus.Ready,
                        Kind = video ? MediaKind.Video : MediaKind.Image, MimeType = video ? "video/mp4" : "image/png",
                        ObjectKey = objectKey, ThumbnailKey = video ? $"media/{gymId}/{assetId}_thumb.png" : objectKey,
                        Width = width, Height = height, DurationSeconds = video ? DemoMedia.ClipSeconds : null,
                        ReadyAt = createdAt, CreatedAt = createdAt, CreatedBy = Author,
                    };
                    var post = new Post
                    {
                        Id = DemoIds.For($"post:{key}"), WorkspaceId = gymId, AuthorUserId = author, Type = type,
                        Caption = captions[i], MediaAssetId = assetId, Status = PostStatus.Published,
                        ExpiresAt = type == PostType.Story ? now + StoryLifetime : null,
                        CreatedAt = createdAt, CreatedBy = Author,
                    };
                    planned.Add(new Planned(post, asset,
                        video ? DemoMedia.Clip(i) : DemoMedia.Png(index, width, height),
                        video ? DemoMedia.Png(index, width, height) : null));
                }
            }

            Plan(PostType.Post, Posts[g]);
            Plan(PostType.Reel, Reels[g]);
            Plan(PostType.Story, Stories[g]);
        }

        return planned;
    }
}
