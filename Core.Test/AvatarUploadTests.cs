using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Infrastructure.FileStorage;
using SkiaSharp;
using Xunit;

namespace Core.Test;

/// <summary>
/// Unit tests for <c>ImageProcessor.ProcessAvatarAsync</c>.
///
/// These tests exercise the image processing pipeline in isolation — no database, no
/// HTTP stack, no DI container. They verify that:
/// - Valid JPEG and PNG inputs are converted to WebP output.
/// - Corrupted or mismatched content fails with <c>Avatar.InvalidImage</c>.
/// - Images over the configured pixel limit are rejected before any pixel decoding.
/// - Oversized images are resized to fit within the configured bounds, aspect ratio kept.
/// - EXIF metadata does not survive the re-encode.
/// </summary>
public sealed class AvatarUploadTests
{
    private static ImageProcessor CreateProcessor() =>
        new(Options.Create(new ImageProcessingOptions
        {
            MaxWidthPx  = 400,
            MaxHeightPx = 400,
            WebPQuality = 85
        }));

    // ── Valid formats produce WebP ────────────────────────────────────────────

    /// <summary>
    /// JPEG and PNG are both supported input formats. Regardless of which format is
    /// supplied, <c>ProcessAvatarAsync</c> must re-encode the image as WebP for storage
    /// efficiency. The test confirms this by inspecting the first 12 bytes of the output
    /// stream for the RIFF/WEBP magic header signature.
    /// </summary>
    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    public async Task ProcessAvatarAsync_valid_image_produces_webp_output(string contentType)
    {
        var processor = CreateProcessor();
        await using var input = CreateImageStream(contentType);

        var result = await processor.ProcessAvatarAsync(input, contentType);
        Assert.True(result.IsSuccess);
        var output = result.Value!;

        // WebP magic bytes: RIFF....WEBP
        var header = new byte[12];
        _ = await output.ReadAsync(header.AsMemory(0, 12));
        Assert.Equal(0x52, header[0]);  // R
        Assert.Equal(0x49, header[1]);  // I
        Assert.Equal(0x46, header[2]);  // F
        Assert.Equal(0x46, header[3]);  // F
        Assert.Equal(0x57, header[8]);  // W
        Assert.Equal(0x45, header[9]);  // E
        Assert.Equal(0x42, header[10]); // B
        Assert.Equal(0x50, header[11]); // P
    }

    /// <summary>
    /// The magic-byte header alone doesn't prove a WebP encoder ran — the output must
    /// actually decode as WebP. <c>SKCodec.EncodedFormat</c> reports the format the
    /// codec detected from the stream contents.
    /// </summary>
    [Fact]
    public async Task ProcessAvatarAsync_output_decodes_as_webp()
    {
        var processor = CreateProcessor();
        await using var input = CreateImageStream("image/jpeg");

        var result = await processor.ProcessAvatarAsync(input, "image/jpeg");
        Assert.True(result.IsSuccess);

        result.Value!.Position = 0;
        using var codec = SKCodec.Create(result.Value);
        Assert.NotNull(codec);
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
    }

    // ── Invalid / mismatched input fails ──────────────────────────────────────

    /// <summary>
    /// An all-zero byte stream has no valid image magic bytes — no format decoder will
    /// accept it. The processor must return a failed <c>Result</c> with code
    /// <c>Avatar.InvalidImage</c> rather than returning a corrupt output stream.
    /// </summary>
    [Fact]
    public async Task ProcessAvatarAsync_wrong_magic_bytes_fails()
    {
        var processor = CreateProcessor();
        // All-zero bytes have no valid magic header
        var fakeJpeg = new MemoryStream(new byte[200]);

        var result = await processor.ProcessAvatarAsync(fakeJpeg, "image/jpeg");

        Assert.False(result.IsSuccess);
        Assert.Equal("Avatar.InvalidImage", result.Error.Code);
    }

    /// <summary>
    /// The declared <c>contentType</c> header must match the actual image format on disk.
    /// Sending real JPEG bytes but claiming they are PNG (or vice versa) must fail with
    /// <c>Avatar.InvalidImage</c>. This prevents clients from bypassing format validation
    /// by lying about the content type.
    /// </summary>
    [Theory]
    [InlineData("image/jpeg", "image/png")]   // JPEG bytes declared as PNG
    [InlineData("image/png",  "image/jpeg")]  // PNG bytes declared as JPEG
    public async Task ProcessAvatarAsync_mismatched_content_type_fails(
        string actualFormat, string claimedType)
    {
        var processor = CreateProcessor();
        await using var stream = CreateImageStream(actualFormat);

        var result = await processor.ProcessAvatarAsync(stream, claimedType);

        Assert.False(result.IsSuccess);
        Assert.Equal("Avatar.InvalidImage", result.Error.Code);
    }

    /// <summary>
    /// A decompression bomb is a tiny file that decodes to an enormous bitmap. The
    /// processor reads encoded dimensions from the codec header and rejects anything
    /// over <c>ImageProcessing:MaxSourcePixels</c> before a single pixel is decoded —
    /// a 200×200 image is fine normally but must fail when the limit is set lower.
    /// </summary>
    [Fact]
    public async Task ProcessAvatarAsync_image_over_pixel_limit_fails()
    {
        var processor = new ImageProcessor(Options.Create(new ImageProcessingOptions
        {
            MaxSourcePixels = 10_000   // 200×200 = 40,000 source pixels → over the limit
        }));
        await using var png = CreateImageStream("image/png", 200, 200);

        var result = await processor.ProcessAvatarAsync(png, "image/png");

        Assert.False(result.IsSuccess);
        Assert.Equal("Avatar.InvalidImage", result.Error.Code);
    }

    // ── Resize ────────────────────────────────────────────────────────────────

    /// <summary>
    /// When an uploaded image exceeds the configured <c>MaxWidthPx</c> or <c>MaxHeightPx</c>,
    /// the processor must proportionally resize it to fit within those bounds before encoding.
    /// This test uses a 800×600 image with a limit of 50×50 and asserts both dimensions
    /// in the decoded output are ≤ 50 px. Prevents oversized files from being stored on disk.
    /// </summary>
    [Fact]
    public async Task ProcessAvatarAsync_oversized_image_is_resized_to_fit_bounds()
    {
        var processor = new ImageProcessor(Options.Create(new ImageProcessingOptions
        {
            MaxWidthPx  = 50,
            MaxHeightPx = 50
        }));

        await using var jpeg = CreateImageStream("image/jpeg", 800, 600);

        var processResult = await processor.ProcessAvatarAsync(jpeg, "image/jpeg");
        Assert.True(processResult.IsSuccess);

        processResult.Value!.Position = 0;
        using var codec = SKCodec.Create(processResult.Value);
        Assert.NotNull(codec);
        Assert.True(codec.Info.Width  <= 50);
        Assert.True(codec.Info.Height <= 50);
    }

    /// <summary>
    /// Resizing must preserve aspect ratio (fit-inside-the-box), never squash. An 800×400
    /// (2:1) image against a 50×50 limit must come out 50×25 — not 50×50.
    /// </summary>
    [Fact]
    public async Task ProcessAvatarAsync_oversized_image_keeps_aspect_ratio()
    {
        var processor = new ImageProcessor(Options.Create(new ImageProcessingOptions
        {
            MaxWidthPx  = 50,
            MaxHeightPx = 50
        }));

        await using var jpeg = CreateImageStream("image/jpeg", 800, 400);

        var result = await processor.ProcessAvatarAsync(jpeg, "image/jpeg");
        Assert.True(result.IsSuccess);

        result.Value!.Position = 0;
        using var codec = SKCodec.Create(result.Value);
        Assert.NotNull(codec);
        Assert.Equal(50, codec.Info.Width);
        Assert.Equal(25, codec.Info.Height);
    }

    // ── Metadata stripping ────────────────────────────────────────────────────

    /// <summary>
    /// JPEG uploads can carry EXIF metadata (GPS coordinates, device info, orientation).
    /// Re-encoding to WebP must not carry any of it forward. The crafted input has a real
    /// EXIF orientation tag (6 = RightTop, readable by the codec); the output must report
    /// the default origin — proof the EXIF block is gone, not just ignored.
    /// </summary>
    [Fact]
    public async Task ProcessAvatarAsync_jpeg_with_exif_produces_output_without_exif()
    {
        var processor = CreateProcessor();
        await using var jpeg = CreateJpegWithExifOrientation();

        // Sanity: the crafted input really does carry a readable EXIF orientation.
        // (SKCodec.Create over a Stream disposes it — go through SKData so we can reuse jpeg.)
        using (var inputData = SKData.Create(jpeg))
        using (var inputCodec = SKCodec.Create(inputData))
        {
            Assert.NotNull(inputCodec);
            Assert.Equal(SKEncodedOrigin.RightTop, inputCodec.EncodedOrigin);
        }
        jpeg.Position = 0;

        var result = await processor.ProcessAvatarAsync(jpeg, "image/jpeg");
        Assert.True(result.IsSuccess);

        result.Value!.Position = 0;
        using var outputCodec = SKCodec.Create(result.Value);
        Assert.NotNull(outputCodec);
        Assert.Equal(SKEncodedOrigin.Default, outputCodec.EncodedOrigin);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static MemoryStream CreateImageStream(string contentType, int width = 10, int height = 10)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.SteelBlue);
            canvas.Flush();
        }

        using var image = SKImage.FromBitmap(bitmap);
        var format = contentType == "image/png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg;
        using var data = image.Encode(format, 90);

        var ms = new MemoryStream();
        data.SaveTo(ms);
        ms.Position = 0;
        return ms;
    }

    /// <summary>
    /// Builds a JPEG carrying a minimal EXIF APP1 segment — a little-endian TIFF block
    /// whose only tag is Orientation (0x0112) = 6 (RightTop / 90° CW). The segment is
    /// inserted right after the SOI marker of a freshly encoded JPEG.
    /// </summary>
    private static MemoryStream CreateJpegWithExifOrientation()
    {
        using var plain = CreateImageStream("image/jpeg", 20, 20);
        var jpeg = plain.ToArray();

        byte[] app1 =
        [
            0xFF, 0xE1, 0x00, 0x22,             // APP1 marker + segment length (34)
            0x45, 0x78, 0x69, 0x66, 0x00, 0x00, // "Exif\0\0"
            0x49, 0x49, 0x2A, 0x00,             // "II" little-endian, TIFF magic 42
            0x08, 0x00, 0x00, 0x00,             // offset to IFD = 8
            0x01, 0x00,                         // one IFD entry
            0x12, 0x01, 0x03, 0x00,             // tag 0x0112 (Orientation), type SHORT
            0x01, 0x00, 0x00, 0x00,             // count = 1
            0x06, 0x00, 0x00, 0x00,             // value = 6 (RightTop)
            0x00, 0x00, 0x00, 0x00              // next IFD offset = none
        ];

        var ms = new MemoryStream();
        ms.Write(jpeg, 0, 2);                    // SOI marker (FF D8)
        ms.Write(app1, 0, app1.Length);
        ms.Write(jpeg, 2, jpeg.Length - 2);
        ms.Position = 0;
        return ms;
    }
}
