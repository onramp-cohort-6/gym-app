using System.Text.Json;
using Core.Api.Common.Serialization;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plain unit tests (no database) for <see cref="DateTimeOffsetFormatConverter"/> — every
/// <c>DateTimeOffset</c> in the API must serialize as <c>ddMMyyyy HH:mm:ss</c> in UTC, per the
/// app-wide date formatting rule. Registered globally in <c>Program.cs</c>'s <c>AddJsonOptions</c>,
/// so this is the one place that actually exercises the format — the MediatR-level integration
/// tests elsewhere call handlers directly and never pass through this converter.
/// </summary>
public sealed class DateTimeOffsetFormatConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new DateTimeOffsetFormatConverter() }
    };

    [Fact]
    public void Serializes_as_ddMMyyyy_HHmmss_in_utc()
    {
        var value = new DateTimeOffset(2026, 8, 9, 14, 5, 3, TimeSpan.Zero);

        var json = JsonSerializer.Serialize(value, Options);

        Assert.Equal("\"09082026 14:05:03\"", json);
    }

    [Fact]
    public void Converts_a_non_utc_offset_to_utc_before_formatting()
    {
        // +05:00 at 19:05:03 is 14:05:03 UTC — the wire format must always reflect UTC,
        // never the original offset, so the frontend can trust it's already UTC.
        var value = new DateTimeOffset(2026, 8, 9, 19, 5, 3, TimeSpan.FromHours(5));

        var json = JsonSerializer.Serialize(value, Options);

        Assert.Equal("\"09082026 14:05:03\"", json);
    }

    [Fact]
    public void Round_trips_its_own_format()
    {
        var original = new DateTimeOffset(2026, 12, 31, 23, 59, 59, TimeSpan.Zero);

        var json = JsonSerializer.Serialize(original, Options);
        var parsed = JsonSerializer.Deserialize<DateTimeOffset>(json, Options);

        Assert.Equal(original, parsed);
    }

    [Fact]
    public void Falls_back_to_standard_iso_parsing_for_older_clients()
    {
        var json = "\"2026-08-09T14:05:03Z\"";

        var parsed = JsonSerializer.Deserialize<DateTimeOffset>(json, Options);

        Assert.Equal(new DateTimeOffset(2026, 8, 9, 14, 5, 3, TimeSpan.Zero), parsed);
    }

    [Fact]
    public void Nullable_DateTimeOffset_uses_the_same_converter()
    {
        DateTimeOffset? value = new DateTimeOffset(2026, 8, 9, 14, 5, 3, TimeSpan.Zero);

        var json = JsonSerializer.Serialize(value, Options);

        Assert.Equal("\"09082026 14:05:03\"", json);
    }
}
