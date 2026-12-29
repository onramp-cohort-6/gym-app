using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace Core.Application.Common.Paging;

/// <summary>
/// The opaque cursor of a <see cref="CursorPage{T}"/> that orders rows newest first with the id as tie-break: the time and
/// id of the last row of the page, written as URL-safe text. A cursor nobody issued is a 422 <c>Cursor.Invalid</c>.
/// </summary>
public static class CursorToken
{
    public static string Encode(DateTimeOffset at, Guid id) =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{at.UtcTicks}.{id:N}")));

    /// <summary>Reads a cursor made by <see cref="Encode"/>; false for anything else.</summary>
    public static bool TryDecode(string? cursor, out DateTimeOffset at, out Guid id)
    {
        at = default;
        id = default;
        try
        {
            var parts = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(cursor ?? string.Empty)).Split('.');
            if (parts.Length == 2 && long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
                && Guid.TryParseExact(parts[1], "N", out id))
            {
                at = new DateTimeOffset(ticks, TimeSpan.Zero);
                return true;
            }
        }
        catch (FormatException)
        {
        }
        catch (ArgumentOutOfRangeException)
        {
        }

        return false;
    }
}
