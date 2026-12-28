using Core.Application.Features.Ai.Knowledge;
using Xunit;

namespace Core.Test;

/// <summary>The approximate-token chunker of the knowledge base (#639). Pure, no Docker.</summary>
public sealed class KnowledgeChunkerTests
{
    // Four characters each, so one approximate token per word and the overlap can be counted in words.
    private static string Words(int count) => string.Join(' ', Enumerable.Range(0, count).Select(i => $"w{i:000}"));

    /// <summary>A short text stays one chunk, unchanged.</summary>
    [Fact]
    public void Short_text_is_one_chunk()
    {
        var chunk = Assert.Single(KnowledgeChunker.Split("  Open from six.\nClosed on Sunday.  "));

        Assert.Equal("Open from six.\nClosed on Sunday.", chunk.Content);
    }

    /// <summary>Nothing but white space gives no chunk.</summary>
    [Fact]
    public void Blank_text_has_no_chunks() => Assert.Empty(KnowledgeChunker.Split(" \n\t "));

    /// <summary>A long text is cut at 500 tokens and each chunk repeats the last 65 of the one before; no word is lost.</summary>
    [Fact]
    public void Long_text_overlaps_and_keeps_every_word()
    {
        var chunks = KnowledgeChunker.Split(Words(990));

        Assert.Equal(3, chunks.Count);
        Assert.All(chunks, c => Assert.InRange(c.TokenCount, 1, KnowledgeChunker.MaxTokens));
        var words = chunks.Select(c => c.Content.Split(' ')).ToList();
        for (var i = 1; i < words.Count; i++)
        {
            var shared = words[i - 1].Intersect(words[i]).Count();
            Assert.InRange(shared, 50, KnowledgeChunker.MaxOverlapTokens);
        }
        Assert.Equal(990, words.SelectMany(w => w).Distinct().Count());
    }

    /// <summary>A cut moves back to the end of a sentence when the chunk stays big enough.</summary>
    [Fact]
    public void Cut_prefers_a_sentence_end()
    {
        var chunks = KnowledgeChunker.Split($"{Words(450)}. {Words(300)}");

        Assert.EndsWith("w449.", chunks[0].Content);
    }

    /// <summary>Arabic counts about twice the tokens of Latin text of the same length.</summary>
    [Fact]
    public void Arabic_counts_more_tokens_than_latin()
    {
        var latin = Assert.Single(KnowledgeChunker.Split("abcdefgh abcdefgh"));
        var arabic = Assert.Single(KnowledgeChunker.Split("الاشتراك الاشتراك"));

        Assert.Equal((4, 8), (latin.TokenCount, arabic.TokenCount));
    }

    /// <summary>Text without spaces is split by characters, never inside a surrogate pair.</summary>
    [Fact]
    public void Very_long_word_is_split()
    {
        var text = "a" + string.Concat(Enumerable.Repeat("😀", 3000));

        var chunks = KnowledgeChunker.Split(text);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, c =>
        {
            Assert.InRange(c.TokenCount, 1, KnowledgeChunker.MaxTokens);
            Assert.False(char.IsLowSurrogate(c.Content[0]));
            Assert.False(char.IsHighSurrogate(c.Content[^1]));
        });
    }
}
