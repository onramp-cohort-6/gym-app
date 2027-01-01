using Core.Application.Features.Ai.Assistant;
using Core.Application.Features.Ai.Knowledge;
using Xunit;

namespace Core.Test;

/// <summary>The pure parts of the assistant: rank fusion, the citation check and the texts. No database, no Docker.</summary>
public sealed class AssistantAnsweringTests
{
    private static KnowledgeMatch Match(string name, double vector, double text) =>
        new(Guid.NewGuid(), Guid.NewGuid(), name, 0, name, vector, text, 0.7 * vector + 0.3 * text);

    /// <summary>A chunk that is first in the vector ranking and third in the word ranking beats one that is second in both only by its ranks.</summary>
    [Fact]
    public void Fusion_adds_the_reciprocal_ranks_of_both_lists()
    {
        var a = Match("a", vector: 0.9, text: 0.1); // vector 1st, text 3rd
        var b = Match("b", vector: 0.8, text: 0.5); // vector 2nd, text 2nd
        var c = Match("c", vector: 0.6, text: 0.9); // vector 3rd, text 1st

        var fused = AssistantAnswering.Fuse([a, b, c]);

        // a: 1/61 + 1/63, b: 1/62 + 1/62, c: 1/63 + 1/61. a and c tie on fused score; the higher vector score wins the tie.
        Assert.Equal(["a", "c", "b"], fused.Select(m => m.Title));
        var expected = 1.0 / 61 + 1.0 / 63;
        Assert.True(expected > 2.0 / 62);
    }

    /// <summary>A chunk with no word in common is only in the vector list, and weak, unrelated chunks are not sources.</summary>
    [Fact]
    public void Fusion_leaves_out_unrelated_chunks_and_keeps_the_best_five()
    {
        var weak = Match("weak", vector: 0.1, text: 0);
        var strong = Enumerable.Range(0, 7).Select(i => Match($"s{i}", vector: 0.9 - i * 0.05, text: 0)).ToList();

        var fused = AssistantAnswering.Fuse([weak, .. strong]);

        Assert.Equal(AssistantAnswering.SourceCount, fused.Count);
        Assert.DoesNotContain(fused, m => m.Title == "weak");
        Assert.Equal("s0", fused[0].Title);
        Assert.Empty(AssistantAnswering.Fuse([weak]));
        Assert.Empty(AssistantAnswering.Fuse([]));
    }

    /// <summary>A shared word alone (a stop word like "the") does not make a source; only the similarity floor does.</summary>
    [Fact]
    public void A_shared_word_alone_is_not_a_source()
    {
        Assert.Empty(AssistantAnswering.Fuse([Match("w", vector: 0.05, text: 0.2)]));
        Assert.Single(AssistantAnswering.Fuse([Match("v", vector: AssistantAnswering.RelevanceFloor, text: 0)]));
    }

    /// <summary>Numbers outside 1..count, zero and numbers too large for an int are removed; valid ones are listed once, in order.</summary>
    [Theory]
    [InlineData("Open [2] and [1] and [2].", 3, "Open [2] and [1] and [2].", new[] { 2, 1 }, 0)]
    [InlineData("Open [4] today.", 3, "Open today.", new int[0], 1)]
    [InlineData("Free [0] [3].", 3, "Free [3].", new[] { 3 }, 1)]
    [InlineData("Huge [99999999999999999999].", 3, "Huge.", new int[0], 1)]
    [InlineData("No markers at all.", 3, "No markers at all.", new int[0], 0)]
    [InlineData("Both [1, 9].", 2, "Both [1].", new[] { 1 }, 1)]
    [InlineData("Both [1,2].", 2, "Both [1][2].", new[] { 1, 2 }, 0)]
    [InlineData("Range [1-9].", 2, "Range [1][2].", new[] { 1, 2 }, 1)]
    [InlineData("Range [2-1].", 2, "Range.", new int[0], 1)]
    [InlineData("Word [Source 9].", 2, "Word.", new int[0], 1)]
    [InlineData("Word [Source 2].", 2, "Word [2].", new[] { 2 }, 0)]
    [InlineData("Mixed [1; 2, 3].", 2, "Mixed [1][2].", new[] { 1, 2 }, 1)]
    [InlineData("Arabic [\u0661] and [\u0662, \u0669].", 2, "Arabic [1] and [2].", new[] { 1, 2 }, 1)]
    [InlineData("Persian [\u06F1].", 2, "Persian [1].", new[] { 1 }, 0)]
    [InlineData("Not a citation [optional] stays.", 2, "Not a citation [optional] stays.", new int[0], 0)]
    public void Citations_outside_the_retrieved_set_are_rejected(string text, int sources, string expected, int[] cited, int rejected)
    {
        var result = AssistantAnswering.CheckCitations(text, sources);

        Assert.Equal(expected, result.Text);
        Assert.Equal(cited, result.Cited);
        Assert.Equal(rejected, result.Rejected);
    }

    /// <summary>Low confidence: no score (the answer cited nothing) or a score under the threshold.</summary>
    [Theory]
    [InlineData(null, true)]
    [InlineData(0.30, true)]
    [InlineData(0.80, false)]
    public void Low_confidence_rule(double? score, bool expected) =>
        Assert.Equal(expected, AssistantAnswering.IsLowConfidence(score is null ? null : (decimal)score));

    /// <summary>Snippets and titles are one line and cut at their length.</summary>
    [Fact]
    public void Snippet_and_title_are_one_short_line()
    {
        Assert.Equal("a b c", AssistantAnswering.Snippet("a\n\n b\tc "));
        Assert.Equal(AssistantAnswering.SnippetLength + 3, AssistantAnswering.Snippet(new string('x', 500)).Length);
        Assert.Equal(AssistantAnswering.TitleLength + 3, AssistantAnswering.TitleFrom(new string('y', 500)).Length);
        Assert.Equal("Short question?", AssistantAnswering.TitleFrom("  Short question? "));
    }
}
