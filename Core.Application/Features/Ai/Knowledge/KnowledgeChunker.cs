using System.Text.RegularExpressions;

namespace Core.Application.Features.Ai.Knowledge;

/// <summary>One piece of a text and its approximate token count.</summary>
public sealed record TextChunk(string Content, int TokenCount);

/// <summary>
/// Cuts a text into overlapping chunks. Token counts are estimated from word length (no tokenizer): about four
/// characters per token for Latin text and two for Arabic and other scripts. Chunks are slices of the original text.
/// </summary>
public static partial class KnowledgeChunker
{
    public const int MaxTokens = 500;
    public const int OverlapTokens = 65;
    public const int MaxOverlapTokens = 80;

    /// <summary>A chunk is cut at the end of a sentence or paragraph only when it still holds this much.</summary>
    private const int MinTokensAtSentenceCut = 400;

    /// <summary>Longer "words" (links, text without spaces) are split, so no unit is bigger than the overlap room.</summary>
    private const int MaxWordLength = 30;

    private readonly record struct Unit(int Start, int End, int Tokens, bool EndsSentence);

    public static IReadOnlyList<TextChunk> Split(string text)
    {
        var units = Units(text);
        var chunks = new List<TextChunk>();
        var start = 0;
        while (start < units.Count)
        {
            var end = start;
            var tokens = 0;
            while (end < units.Count && tokens + units[end].Tokens <= MaxTokens)
                tokens += units[end++].Tokens;

            if (end < units.Count)
                (end, tokens) = CutAtSentence(units, end, tokens);

            chunks.Add(new TextChunk(text[units[start].Start..units[end - 1].End], tokens));
            if (end == units.Count)
                break;

            // Step back over the overlap. The chunk is far longer than the overlap, so this always moves forward.
            var next = end;
            var overlap = 0;
            while (overlap < OverlapTokens && overlap + units[next - 1].Tokens <= MaxOverlapTokens)
                overlap += units[--next].Tokens;
            start = next;
        }

        return chunks;
    }

    private static (int End, int Tokens) CutAtSentence(List<Unit> units, int end, int tokens)
    {
        var kept = tokens;
        for (var cut = end; kept >= MinTokensAtSentenceCut; cut--)
        {
            if (units[cut - 1].EndsSentence)
                return (cut, kept);
            kept -= units[cut - 1].Tokens;
        }

        return (end, tokens);
    }

    private static List<Unit> Units(string text)
    {
        var units = new List<Unit>();
        foreach (Match word in Words().Matches(text))
        {
            var wordEnd = word.Index + word.Length;
            for (var start = word.Index; start < wordEnd;)
            {
                var end = Math.Min(start + MaxWordLength, wordEnd);
                // Never between the two halves of a surrogate pair.
                if (end < wordEnd && char.IsHighSurrogate(text[end - 1]))
                    end--;
                var endsSentence = end == wordEnd && (text[end - 1] is '.' or '!' or '?' or '؟' || StartsNewLine(text, end));
                units.Add(new Unit(start, end, Estimate(text.AsSpan(start, end - start)), endsSentence));
                start = end;
            }
        }

        return units;
    }

    private static bool StartsNewLine(string text, int index)
    {
        for (; index < text.Length && char.IsWhiteSpace(text[index]); index++)
        {
            if (text[index] == '\n')
                return true;
        }

        return false;
    }

    private static int Estimate(ReadOnlySpan<char> word)
    {
        var perToken = 4;
        foreach (var c in word)
        {
            // Past the Latin blocks (punctuation such as curly quotes aside), a token holds fewer characters.
            if (c >= '\u0250' && char.IsLetter(c))
            {
                perToken = 2;
                break;
            }
        }

        return (word.Length + perToken - 1) / perToken;
    }

    [GeneratedRegex(@"\S+")]
    private static partial Regex Words();
}
