using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace Core.Application.Common.Paging;

/// <summary>
/// The opaque cursor of a <see cref="CursorPage{T}"/>: <c>createdAt</c> + <c>id</c> of the last row of a page, base64url encoded.
/// </summary>
public static class CursorCodec
{
    public static string Encode(DateTimeOffset createdAt, Guid id) =>
        Base64Url.EncodeToString(Encoding.ASCII.GetBytes(
            string.Create(CultureInfo.InvariantCulture, $"{createdAt.UtcTicks}|{id:N}")));

    /// <summary>False for anything <see cref="Encode"/> did not make.</summary>
    public static bool TryDecode(string cursor, out DateTimeOffset createdAt, out Guid id)
    {
        createdAt = default;
        id = default;
        if (!Base64Url.IsValid(cursor))
            return false;

        var parts = Encoding.ASCII.GetString(Base64Url.DecodeFromChars(cursor)).Split('|');
        if (parts.Length != 2
            || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
            || ticks > DateTimeOffset.MaxValue.UtcTicks
            || !Guid.TryParseExact(parts[1], "N", out id))
            return false;

        createdAt = new DateTimeOffset(ticks, TimeSpan.Zero);
        return true;
    }
}
