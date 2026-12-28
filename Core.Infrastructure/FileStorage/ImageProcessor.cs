using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using SkiaSharp;

namespace Core.Infrastructure.FileStorage;

public sealed class ImageProcessor(IOptions<ImageProcessingOptions> options) : IImageProcessor
{
    private readonly ImageProcessingOptions _options = options.Value;

    public async Task<Result<Stream>> ProcessAvatarAsync(Stream inputStream, string contentType, CancellationToken cancellationToken = default)
    {
        var buffer = new MemoryStream();
        await inputStream.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        if (!ValidateMagicBytes(buffer, contentType))
            return InvalidImage("File content does not match the declared image type.");

        buffer.Position = 0;
        using var data = SKData.Create(buffer);

        // Dimensions come from the codec header alone — before a single pixel is decoded —
        // so decompression bombs are rejected without ever allocating pixel memory.
        using var codec = data is null ? null : SKCodec.Create(data);
        if (codec is null)
            return InvalidImage("File could not be decoded as a valid image.");

        if ((long)codec.Info.Width * codec.Info.Height > _options.MaxSourcePixels)
            return InvalidImage("Image dimensions exceed the allowed pixel limit.");

        var pixelInfo = new SKImageInfo(codec.Info.Width, codec.Info.Height,
            SKColorType.Bgra8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(pixelInfo);

        // Animated inputs (GIF/WebP) decode to frame 0 only — the first frame is what gets
        // stored, matching the single-frame WebP the previous encoder produced.
        try
        {
            if (codec.GetPixels(pixelInfo, bitmap.GetPixels()) != SKCodecResult.Success)
                return InvalidImage("File could not be decoded as a valid image.");
        }
        catch
        {
            return InvalidImage("File could not be decoded as a valid image.");
        }

        SKBitmap? resized = null;
        try
        {
            var source = bitmap;
            if (bitmap.Width > _options.MaxWidthPx || bitmap.Height > _options.MaxHeightPx)
            {
                // ResizeMode.Max equivalent: scale down to fit inside the box, aspect ratio kept.
                var scale = Math.Min(
                    (double)_options.MaxWidthPx / bitmap.Width,
                    (double)_options.MaxHeightPx / bitmap.Height);
                var targetInfo = new SKImageInfo(
                    Math.Max(1, (int)Math.Round(bitmap.Width * scale)),
                    Math.Max(1, (int)Math.Round(bitmap.Height * scale)),
                    pixelInfo.ColorType, pixelInfo.AlphaType);
                resized = bitmap.Resize(targetInfo, new SKSamplingOptions(SKCubicResampler.Mitchell));
                ArgumentNullException.ThrowIfNull(resized);
                source = resized;
            }

            // Re-encoding to WebP drops all metadata — EXIF, ICC, XMP — so the stored avatar
            // carries none of it. EXIF orientation is deliberately NOT applied: pixels are
            // stored exactly as decoded, same as the pipeline did before.
            using var image = SKImage.FromBitmap(source);
            using var encoded = image.Encode(SKEncodedImageFormat.Webp, _options.WebPQuality);

            var output = new MemoryStream();
            encoded.SaveTo(output);
            output.Position = 0;
            return Result<Stream>.Success(output);
        }
        finally
        {
            resized?.Dispose();
        }
    }

    public Result<ProcessedImage> ProcessMedia(byte[] content, string contentType, int maxWidth, int maxHeight)
    {
        static Result<ProcessedImage> Invalid(string message) =>
            Result<ProcessedImage>.Failure(Error.Validation("Media.InvalidImage", message));

        using var header = new MemoryStream(content, writable: false);
        if (!ValidateMagicBytes(header, contentType))
            return Invalid("The file is not an image of the declared type.");

        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data);
        if (codec is null)
            return Invalid("The file could not be read as an image.");

        var origin = codec.EncodedOrigin;
        var swapped = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var width = swapped ? codec.Info.Height : codec.Info.Width;
        var height = swapped ? codec.Info.Width : codec.Info.Height;

        // Checked from the header, before any pixel memory is allocated.
        if (width > maxWidth || height > maxHeight)
            return Invalid($"The image is larger than {maxWidth}x{maxHeight}.");

        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(info);
        if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
            return Invalid("The file could not be read as an image.");

        using var upright = new SKBitmap(new SKImageInfo(width, height, info.ColorType, info.AlphaType));
        using (var canvas = new SKCanvas(upright))
        {
            canvas.SetMatrix(OrientationMatrix(origin, width, height));
            canvas.DrawBitmap(bitmap, 0, 0);
        }

        using var image = SKImage.FromBitmap(upright);
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, _options.WebPQuality);
        return Result<ProcessedImage>.Success(new ProcessedImage(encoded.ToArray(), "image/webp", width, height));
    }

    /// <summary>Maps stored pixels to the upright picture of size <paramref name="w"/> x <paramref name="h"/>.</summary>
    private static SKMatrix OrientationMatrix(SKEncodedOrigin origin, int w, int h) => origin switch
    {
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, w, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, w, -1, 0, h, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, h, 0, 0, 1),
        _ => SKMatrix.Identity,
    };

    private static Result<Stream> InvalidImage(string message) =>
        Result<Stream>.Failure(Error.Validation("Avatar.InvalidImage", message));

    private static bool ValidateMagicBytes(Stream stream, string contentType)
    {
        var header = new byte[12];
        int read = stream.Read(header, 0, header.Length);
        if (read < 4) return false;

        return contentType switch
        {
            "image/jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            "image/png"  => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            "image/gif"  => header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38,
            "image/webp" => read >= 12
                            && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                            && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
    }
}
