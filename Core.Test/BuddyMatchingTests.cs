using Core.Application.Features.Ai.Buddy;
using Core.Domain.Gyms;
using Xunit;
using Slot = Core.Application.Features.Gyms.Contracts.PreferredTimeSlot;

namespace Core.Test;

/// <summary>The pure buddy matching rules (M11.7-B): overlap, level, score, factors and the profile hash. No database.</summary>
public sealed class BuddyMatchingTests
{
    private static Slot Monday(string from, string to) => new(DayOfWeek.Monday, TimeOnly.Parse(from), TimeOnly.Parse(to));

    /// <summary>Half of the smaller schedule overlaps, so the overlap is 0.5; a different day or no times is 0.</summary>
    [Fact]
    public void Time_overlap_is_a_share_of_the_smaller_schedule()
    {
        Assert.Equal(0.5, BuddyMatching.TimeOverlap([Monday("06:00", "08:00")], [Monday("07:00", "10:00")]), 3);
        Assert.Equal(0, BuddyMatching.TimeOverlap([Monday("06:00", "08:00")], [new Slot(DayOfWeek.Tuesday, new TimeOnly(6, 0), new TimeOnly(8, 0))]));
        Assert.Equal(0, BuddyMatching.TimeOverlap([], [Monday("06:00", "08:00")]));
    }

    /// <summary>The same level is 1, the next one 0.5, further apart or unknown 0.</summary>
    [Fact]
    public void Level_closeness_steps_down_with_distance()
    {
        Assert.Equal(1, BuddyMatching.LevelCloseness(ExperienceLevel.Beginner, ExperienceLevel.Beginner));
        Assert.Equal(0.5, BuddyMatching.LevelCloseness(ExperienceLevel.Beginner, ExperienceLevel.Intermediate));
        Assert.Equal(0, BuddyMatching.LevelCloseness(ExperienceLevel.Beginner, ExperienceLevel.Advanced));
        Assert.Equal(0, BuddyMatching.LevelCloseness(null, ExperienceLevel.Advanced));
    }

    /// <summary>With a vector the three parts are weighted 0.5, 0.3 and 0.2; the factors name only what is really shared.</summary>
    [Fact]
    public void Score_combines_similarity_times_and_level_and_names_the_factors()
    {
        var me = new BuddyProfile("get stronger", ExperienceLevel.Intermediate, [Monday("06:00", "08:00")]);
        var other = new BuddyProfile("lift heavy", ExperienceLevel.Intermediate, [Monday("06:00", "08:00")]);

        var score = BuddyMatching.Score(me, other, 0.8);

        Assert.Equal(0.5 * 0.8 + 0.3 + 0.2, score.Score, 3);
        Assert.Equal(["Similar goals", "Both Intermediate", "Both free on Mon"], score.Factors);
    }

    /// <summary>Without a vector only times and level count, and "Similar goals" is never claimed.</summary>
    [Fact]
    public void Score_without_a_vector_uses_times_and_level_only()
    {
        var me = new BuddyProfile(null, ExperienceLevel.Beginner, []);
        var other = new BuddyProfile("anything", ExperienceLevel.Beginner, []);

        var score = BuddyMatching.Score(me, other, null);

        Assert.Equal(0.4, score.Score, 3);
        Assert.Equal(["Both Beginner"], score.Factors);
    }

    /// <summary>Two members who share nothing have no factor and so are not suggested.</summary>
    [Fact]
    public void Score_has_no_factor_when_nothing_is_shared()
    {
        var me = new BuddyProfile("a", ExperienceLevel.Beginner, [Monday("06:00", "07:00")]);
        var other = new BuddyProfile("b", ExperienceLevel.Advanced, [Monday("18:00", "19:00")]);

        Assert.Empty(BuddyMatching.Score(me, other, 0.1).Factors);
    }

    /// <summary>The embedded text is built from what the member wrote, and the hash follows the text and the model.</summary>
    [Fact]
    public void Profile_text_and_hash_change_with_the_profile_and_the_model()
    {
        Assert.Null(BuddyMatching.ProfileText(new BuddyProfile("  ", null, [])));

        var text = BuddyMatching.ProfileText(new BuddyProfile("Lose weight", ExperienceLevel.Beginner, [Monday("06:00", "08:00")]))!;
        Assert.Equal("Goals: Lose weight\nExperience level: Beginner\nPreferred times: Mon 06:00-08:00", text);
        Assert.Equal(BuddyMatching.ProfileHash("m1", text), BuddyMatching.ProfileHash("m1", text));
        Assert.NotEqual(BuddyMatching.ProfileHash("m1", text), BuddyMatching.ProfileHash("m2", text));
        Assert.NotEqual(BuddyMatching.ProfileHash("m1", text), BuddyMatching.ProfileHash("m1", text + "!"));
    }
}
