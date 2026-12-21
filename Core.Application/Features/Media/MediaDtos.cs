using System.Text.Json.Serialization;
using Core.Domain.Media;

namespace Core.Application.Features.Media;

/// <summary>Where and how to upload: PUT the file to <paramref name="UploadUrl"/> with exactly these headers, then call mark-uploaded.</summary>
public sealed record MediaUploadDto(Guid Id, string UploadUrl, IReadOnlyDictionary<string, string> Headers, DateTimeOffset ExpiresAt);

/// <summary>An asset's state. <c>kind</c> and <c>status</c> go over the wire as names (<c>Image</c>, <c>Pending</c>), like every gym enum.</summary>
public sealed record MediaStatusDto(
    Guid Id,
    [property: JsonConverter(typeof(JsonStringEnumConverter<MediaKind>))] MediaKind Kind,
    [property: JsonConverter(typeof(JsonStringEnumConverter<MediaStatus>))] MediaStatus Status,
    string? FailureReason,
    DateTimeOffset? ReadyAt);
