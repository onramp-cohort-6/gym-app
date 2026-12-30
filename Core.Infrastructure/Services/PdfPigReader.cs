using System.Text;
using Core.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Core.Infrastructure.Services;

/// <inheritdoc cref="IPdfReader"/>
public sealed class PdfPigReader(ILogger<PdfPigReader> logger) : IPdfReader
{
    public bool IsPdf(byte[] content)
    {
        if (!content.AsSpan().StartsWith("%PDF-"u8))
            return false;
        try
        {
            using var document = PdfDocument.Open(content);
            return document.NumberOfPages > 0;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "A file could not be opened as a PDF");
            return false;
        }
    }

    public string? ExtractText(byte[] content, int maxPages, int maxCharacters)
    {
        if (!IsPdf(content))
            return null;
        try
        {
            using var document = PdfDocument.Open(content);
            if (document.NumberOfPages > maxPages)
                return null;

            var text = new StringBuilder();
            foreach (var page in document.GetPages())
            {
                // PostgreSQL text cannot hold the NUL character.
                var pageText = ContentOrderTextExtractor.GetText(page).Replace("\0", string.Empty).Trim();
                if (pageText.Length == 0)
                    continue;
                if (text.Length > 0)
                    text.Append("\n\n");
                text.Append(pageText);
                if (text.Length > maxCharacters)
                    return null;
            }

            // The round trip replaces unpaired surrogates, which the database refuses.
            return text.Length == 0 ? null : Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(text.ToString()));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "The text of a PDF could not be read");
            return null;
        }
    }
}
