using Core.Application.Features.Social.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>M7 samples: posts, reels, stories, comments and the moderation list of the sample gym.</summary>
public static class SocialSamples
{
    private const string Cdn = "https://cdn.example.com/media/";

    private static PostDto Post(int n, PostType type, SampleMember author, string? caption, int hoursAgo, int likes, int comments, int views, bool liked)
    {
        var id = Guid.Parse($"6a1d0007-0001-4000-8000-{n:D12}");
        var media = Guid.Parse($"6a1d0007-0009-4000-8000-{n:D12}");
        var created = Now.AddHours(-hoursAgo);
        // Photos are 3:4 (post 1) or 1:1; reels and stories are 9:16.
        var height = type != PostType.Post ? 1920 : n == 1 ? 1440 : 1080;
        return new(id, type, author.Ref, caption, media, $"{Cdn}{media:N}.webp", type == PostType.Post ? null : $"{Cdn}{media:N}-thumb.webp",
            1080, height, PostStatus.Published, created, type == PostType.Story ? created.AddHours(24) : null, likes, comments, views, liked);
    }

    public static readonly IReadOnlyList<PostDto> Posts =
    [
        Post(1, PostType.Post, Nour, "New deadlift PR: 120 kg! Thanks coach Hadi 💪", 2, 34, 6, 0, true),
        Post(2, PostType.Reel, Omar, "Morning HIIT, 20 minutes, no excuses.", 5, 51, 9, 412, false),
        Post(3, PostType.Post, Hadi, "Reminder: the Saturday mobility class moves to 10:00 this week.", 9, 18, 2, 0, false),
        Post(4, PostType.Reel, Sara, "Kettlebell flow for beginners.", 20, 77, 14, 1290, true),
        Post(5, PostType.Post, Layla, "Day 11 of the December challenge ✅", 26, 22, 4, 0, false),
        Post(6, PostType.Post, Rami, "أول أسبوع في النادي، الأجواء رائعة!", 40, 29, 7, 0, true),
    ];

    public static readonly IReadOnlyList<PostDto> Stories =
    [
        Post(11, PostType.Story, Nour, "Leg day 🔥", 1, 0, 0, 23, false),
        Post(12, PostType.Story, Nour, null, 3, 0, 0, 31, false),
        Post(13, PostType.Story, Karim, "Back after a long break", 6, 0, 0, 12, false),
        Post(14, PostType.Story, Sara, null, 15, 0, 0, 40, false),
    ];

    public static IEnumerable<PostDto> All => Posts.Concat(Stories);

    public static IReadOnlyList<StoryGroupDto> StoryGroups(IReadOnlySet<Guid> seen) =>
        Stories.GroupBy(s => s.Author.UserId)
            .Select(g => new StoryGroupDto(g.First().Author, g.Any(s => !seen.Contains(s.Id)),
                g.Select(s => new StoryDto(s.Id, s.MediaUrl, s.Caption, s.CreatedAt, s.ExpiresAt!.Value, seen.Contains(s.Id))).ToList()))
            .OrderByDescending(g => g.HasUnseen).ToList();

    /// <summary>Stories the caller has already seen, so "unseen first" shows in the sample.</summary>
    public static readonly IReadOnlySet<Guid> SeenStories = new HashSet<Guid> { Guid.Parse("6a1d0007-0001-4000-8000-000000000014") };

    public static readonly IReadOnlyList<StoryViewerDto> Viewers =
    [
        new(Layla.Ref, Now.AddMinutes(-12)), new(Omar.Ref, Now.AddMinutes(-25)), new(Sara.Ref, Now.AddMinutes(-41)),
        new(Hadi.Ref, Now.AddMinutes(-58)), new(Rami.Ref, Now.AddMinutes(-70)),
    ];

    private static CommentDto Comment(int n, Guid postId, Guid? parent, SampleMember author, string body, int minutesAgo, int likes, int replies) =>
        new(Guid.Parse($"6a1d0007-0002-4000-8000-{n:D12}"), postId, parent, author.Ref, body, CommentStatus.Published, Now.AddMinutes(-minutesAgo), likes, replies, false);

    public static readonly IReadOnlyList<CommentDto> Comments =
    [
        Comment(1, Posts[0].Id, null, Hadi, "Clean form, well deserved!", 90, 8, 2),
        Comment(2, Posts[0].Id, null, Layla, "Congrats Nour 🎉", 80, 3, 0),
        Comment(3, Posts[0].Id, null, Omar, "Next stop 130 kg", 60, 2, 0),
        Comment(4, Posts[0].Id, null, Karim, "Inspiring.", 30, 1, 0),
    ];

    public static readonly IReadOnlyList<CommentDto> Replies =
    [
        Comment(21, Posts[0].Id, Comments[0].Id, Nour, "Thank you coach!", 85, 4, 0),
        Comment(22, Posts[0].Id, Comments[0].Id, Sara, "Agreed, great lockout.", 70, 1, 0),
        Comment(23, Posts[0].Id, Comments[0].Id, Rami, "شغل ممتاز", 50, 0, 0),
    ];

    public static readonly IReadOnlyList<ModeratedContentDto> Moderation =
    [
        new(Posts[1].Id, ModerationContentType.Reel, Omar.Ref, Posts[1].Caption, Posts[1].ThumbnailUrl, ModerationContentStatus.Published, null, Posts[1].CreatedAt),
        new(Guid.Parse("6a1d0007-0001-4000-8000-000000000031"), ModerationContentType.Post, Karim.Ref, "Selling supplements, DM me for prices", null,
            ModerationContentStatus.Hidden, "Moderation", Now.AddDays(-2)),
        new(Guid.Parse("6a1d0007-0002-4000-8000-000000000031"), ModerationContentType.Comment, Rami.Ref, "Off-topic link removed by staff", null,
            ModerationContentStatus.Hidden, "Moderation", Now.AddDays(-1)),
        new(Comments[1].Id, ModerationContentType.Comment, Layla.Ref, Comments[1].Body, null, ModerationContentStatus.Published, null, Comments[1].CreatedAt),
        new(Stories[0].Id, ModerationContentType.Story, Nour.Ref, Stories[0].Caption, Stories[0].ThumbnailUrl, ModerationContentStatus.Published, null, Stories[0].CreatedAt),
    ];
}
