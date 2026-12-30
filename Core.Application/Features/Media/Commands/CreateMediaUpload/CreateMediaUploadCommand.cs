using System.Text.Json.Serialization;
using Core.Application.Common.Cqrs;
using Core.Domain.Media;

namespace Core.Application.Features.Media.Commands.CreateMediaUpload;

/// <summary>
/// Starts a direct image, video or PDF upload (<c>POST /media/uploads</c>): creates a Pending asset in the session gym and returns a presigned PUT URL.
/// <c>kind</c> is sent as its name (<c>Image</c>, <c>Video</c>, <c>Document</c>). The client declares type, size, dimensions and, for a video,
/// its duration; the stored object is checked against type and size when the upload is marked done, and the worker checks the real content.
/// </summary>
public sealed record CreateMediaUploadCommand(
    [property: JsonConverter(typeof(JsonStringEnumConverter<MediaKind>))] MediaKind Kind,
    string MimeType,
    long SizeBytes,
    int Width,
    int Height,
    int? DurationSeconds = null) : ICommand<MediaUploadDto>;
