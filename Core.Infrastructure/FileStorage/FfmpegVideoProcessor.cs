using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;

namespace Core.Infrastructure.FileStorage;

/// <summary>
/// <see cref="IVideoProcessor"/> over the <c>ffprobe</c> and <c>ffmpeg</c> programs on the PATH. Every run gets its arguments as a list
/// (no shell), may only open local files, reads its input as MP4/QuickTime only (no playlists) and is killed after a timeout.
/// </summary>
public sealed class FfmpegVideoProcessor(IImageProcessor imageProcessor, IOptions<MediaOptions> options) : IVideoProcessor
{
    /// <summary>Slack for the last audio frame of a video cut at exactly the maximum; a second more is still refused.</summary>
    private const double DurationToleranceSeconds = 0.5;

    private const string Unsupported = "The file is not a supported video. Use MP4 or QuickTime with H.264.";

    private readonly MediaOptions _options = options.Value;

    private sealed record Probe(string? Codec, int Width, int Height, double Seconds);

    public async Task<Result<ProcessedVideo>> ProcessAsync(string inputPath, string workDirectory, CancellationToken cancellationToken = default)
    {
        static Result<ProcessedVideo> Invalid(string message, string code = "Media.InvalidVideo") =>
            Result<ProcessedVideo>.Failure(Error.Validation(code, message));

        var source = await ProbeAsync(inputPath, cancellationToken);
        if (source is null || source.Codec != "h264")
            return Invalid(Unsupported);
        if (source.Width < 1 || source.Height < 1 || source.Width > _options.MaxVideoWidth || source.Height > _options.MaxVideoHeight)
            return Invalid($"The video is larger than {_options.MaxVideoWidth}x{_options.MaxVideoHeight}.");

        // First video and first audio track only: phones add data tracks that can hold the location.
        var output = Path.Combine(workDirectory, "output.mp4");
        if (!await FfmpegAsync(cancellationToken,
                "-i", inputPath, "-map", "0:v:0", "-map", "0:a:0?", "-c", "copy",
                "-map_metadata", "-1", "-map_chapters", "-1", "-movflags", "+faststart", "-f", "mp4", output))
            return Invalid(Unsupported);

        // Measured on the rewritten file: its duration comes from the packets, not from what the upload's header claims.
        var written = await ProbeAsync(output, cancellationToken);
        if (written is null || written.Seconds <= 0)
            return Invalid(Unsupported);
        if (written.Seconds > _options.MaxVideoSeconds + DurationToleranceSeconds)
            return Invalid($"The video must be at most {_options.MaxVideoSeconds} seconds.", "Media.VideoTooLong");

        var frame = Path.Combine(workDirectory, "frame.png");
        if (!await FfmpegAsync(cancellationToken, "-i", output, "-frames:v", "1", "-update", "1", "-c:v", "png", frame)
            || !File.Exists(frame))
            return Invalid(Unsupported);

        // Not every ffmpeg build can write WebP, so the frame goes through the image processor.
        var thumbnail = imageProcessor.ProcessMedia(
            await File.ReadAllBytesAsync(frame, cancellationToken), "image/png", _options.MaxVideoWidth, _options.MaxVideoHeight);
        if (!thumbnail.IsSuccess)
            return Invalid(Unsupported);

        var seconds = Math.Clamp((int)Math.Round(written.Seconds), 1, _options.MaxVideoSeconds);
        return Result<ProcessedVideo>.Success(new ProcessedVideo(output, thumbnail.Value!.Content, source.Width, source.Height, seconds));
    }

    /// <summary>The first video stream as it is displayed (rotation applied), or null when the file cannot be read.</summary>
    private async Task<Probe?> ProbeAsync(string path, CancellationToken cancellationToken)
    {
        var (exitCode, stdout, _) = await RunAsync("ffprobe",
        [
            "-v", "error", "-protocol_whitelist", "file", "-f", "mov", "-select_streams", "v:0",
            "-show_entries", "stream=codec_name,width,height:stream_side_data=rotation:format=duration", "-of", "json", path,
        ], cancellationToken);
        if (exitCode != 0)
            return null;

        using var json = JsonDocument.Parse(stdout);
        if (!json.RootElement.TryGetProperty("streams", out var streams) || streams.GetArrayLength() == 0)
            return null;

        var stream = streams[0];
        var width = stream.TryGetProperty("width", out var w) ? w.GetInt32() : 0;
        var height = stream.TryGetProperty("height", out var h) ? h.GetInt32() : 0;
        var rotation = 0d;
        if (stream.TryGetProperty("side_data_list", out var sideData))
            foreach (var entry in sideData.EnumerateArray())
                if (entry.TryGetProperty("rotation", out var r))
                    rotation = r.GetDouble();
        // A phone records portrait as a landscape picture plus a quarter turn.
        if (Math.Abs(rotation) % 180 == 90)
            (width, height) = (height, width);

        var seconds = json.RootElement.TryGetProperty("format", out var format) && format.TryGetProperty("duration", out var d)
            && double.TryParse(d.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : 0;

        return new Probe(stream.TryGetProperty("codec_name", out var codec) ? codec.GetString() : null, width, height, seconds);
    }

    /// <summary>False when ffmpeg refuses the file.</summary>
    private async Task<bool> FfmpegAsync(CancellationToken cancellationToken, params string[] arguments)
    {
        var (exitCode, _, stderr) = await RunAsync("ffmpeg",
            ["-nostdin", "-v", "error", "-y", "-protocol_whitelist", "file", "-f", "mov", .. arguments], cancellationToken);
        if (exitCode != 0 && stderr.Contains("No space left", StringComparison.OrdinalIgnoreCase))
            throw new IOException("ffmpeg ran out of disk space.");
        return exitCode == 0;
    }

    /// <summary>Throws when the program is missing, runs too long or is killed by a signal: none of these says the file is bad.</summary>
    private async Task<(int ExitCode, string Stdout, string Stderr)> RunAsync(string program, IEnumerable<string> arguments, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(program) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        Process process;
        try
        {
            process = Process.Start(start)!;
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException($"{program} could not be started. Is FFmpeg installed?", ex);
        }

        using (process)
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.VideoToolTimeoutSeconds)));
            try
            {
                var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
                var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
                await process.WaitForExitAsync(timeout.Token);
                // 128 + the signal number, or 255 when ffmpeg catches an interrupt itself. Higher codes such as 183 (invalid
                // data) or 234 (invalid argument) are ffmpeg refusing the file.
                if (process.ExitCode is (> 128 and < 160) or 255)
                    throw new InvalidOperationException($"{program} was stopped by a signal (exit code {process.ExitCode}).");
                return (process.ExitCode, await stdout, await stderr);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"{program} took longer than {_options.VideoToolTimeoutSeconds} seconds.");
            }
            finally
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
        }
    }
}
