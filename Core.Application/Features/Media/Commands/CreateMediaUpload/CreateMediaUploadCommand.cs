using System.Text.Json.Serialization;
using Core.Application.Common.Cqrs;
using Core.Domain.Media;

namespace Core.Application.Features.Media.Commands.CreateMediaUpload;

/// <summary>
/// Starts a direct image upload (<c>POST /media/uploads</c>): creates a Pending asset in the session gym and returns a presigned PUT URL.
/// <c>kind</c> is sent as its name (<c>Image</c>). The client declares type, size and dimensions; the stored object is checked against them when the upload is marked done. Video is a later slice.
/// </summary>
public sealed record CreateMediaUploadCommand(
    [property: JsonConverter(typeof(JsonStringEnumConverter<MediaKind>))] MediaKind Kind,
    string MimeType,
    long SizeBytes,
    int Width,
    int Height) : ICommand<MediaUploadDto>;
