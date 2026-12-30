namespace Core.Application.Common.Interfaces;

/// <summary>Reads uploaded PDF files. A broken or hostile file is an answer, never an exception.</summary>
public interface IPdfReader
{
    /// <summary>True when the bytes open as a PDF with at least one page.</summary>
    bool IsPdf(byte[] content);

    /// <summary>
    /// The text of every page. Null when the file cannot be read, has no text, or has more than
    /// <paramref name="maxPages"/> pages or <paramref name="maxCharacters"/> characters.
    /// </summary>
    string? ExtractText(byte[] content, int maxPages, int maxCharacters);
}
