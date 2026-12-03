using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Common.Webhooks;

namespace Core.Infrastructure.Webhooks;

/// <summary>Result of one HTTP delivery attempt.</summary>
/// <param name="StatusCode">The HTTP status, or null when no response arrived.</param>
/// <param name="Error">Why it failed; null for a 2xx.</param>
/// <param name="Blocked">True when the SSRF guard refused the target (never retried).</param>
public sealed record WebhookSendResult(int? StatusCode, string? Error, long DurationMs, string? ResponseSnippet, bool Blocked)
{
    public bool IsSuccess => StatusCode is >= 200 and < 300;
}

public interface IWebhookSender
{
    Task<WebhookSendResult> SendAsync(string url, string eventType, Guid deliveryId, long timestamp, string signature, string body,
        CancellationToken cancellationToken);
}

/// <summary>
/// Sends the signed request. SSRF defence at send time: the host is resolved by this class's own connect callback, every
/// resolved address must be public, and the socket is opened to exactly those validated addresses — so there is no window
/// between "checked" and "connected" for DNS rebinding. No redirects are followed (a 3xx is a failed attempt), no proxy is used,
/// the whole request is bounded by <see cref="WebhookOptions.TimeoutSeconds"/>, and only the first bytes of the response are read.
/// </summary>
public sealed class WebhookSender : IWebhookSender, IDisposable
{
    private readonly WebhookOptions _options;
    private readonly HttpClient _client;

    public WebhookSender(IOptions<WebhookOptions> options)
    {
        _options = options.Value;
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(Math.Min(5, Math.Max(1, _options.TimeoutSeconds))),
            PooledConnectionLifetime = TimeSpan.FromMinutes(2), // bounded reuse of validated connections: DNS is re-resolved and re-checked after it
            ConnectCallback = ConnectValidatedAsync,
        };
        _client = new HttpClient(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
    }

    public async Task<WebhookSendResult> SendAsync(string url, string eventType, Guid deliveryId, long timestamp, string signature,
        string body, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        long Elapsed() => (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;

        // Send-time counterpart of the configure-time syntax rules (an old row, or an option flipped since, must not slip through).
        var problem = WebhookUrlGuard.CheckSyntax(url, _options, out var uri);
        if (problem is not null)
            return new WebhookSendResult(null, $"Target refused: {problem}", Elapsed(), null, Blocked: true);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.TimeoutSeconds)));
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = new ByteArrayContent(Encoding.UTF8.GetBytes(body)),
            };
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
            request.Headers.UserAgent.ParseAdd("CoreStarter-Webhooks/1.0");
            request.Headers.TryAddWithoutValidation(WebhookSignature.EventHeader, eventType);
            request.Headers.TryAddWithoutValidation(WebhookSignature.DeliveryHeader, deliveryId.ToString());
            request.Headers.TryAddWithoutValidation(WebhookSignature.TimestampHeader, timestamp.ToString());
            request.Headers.TryAddWithoutValidation(WebhookSignature.SignatureHeader, signature);

            using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            var status = (int)response.StatusCode;
            var snippet = await ReadSnippetAsync(response, timeout.Token);
            var error = status is >= 200 and < 300
                ? null
                : status is >= 300 and < 400
                    ? $"Endpoint answered {status} (redirects are not followed)."
                    : $"Endpoint answered {status}.";
            return new WebhookSendResult(status, error, Elapsed(), snippet, Blocked: false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new WebhookSendResult(null, $"Timed out after {_options.TimeoutSeconds} seconds.", Elapsed(), null, Blocked: false);
        }
        catch (Exception ex)
        {
            var blocked = FindBlocked(ex);
            if (blocked is not null)
                return new WebhookSendResult(null, $"Target refused: {blocked.Message}", Elapsed(), null, Blocked: true);
            var root = ex.GetBaseException();
            return new WebhookSendResult(null, Truncate($"{root.GetType().Name}: {root.Message}", 500), Elapsed(), null, Blocked: false);
        }
    }

    private async Task<string?> ReadSnippetAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var max = Math.Max(0, _options.MaxResponseSnippetBytes);
            if (max == 0) return null;
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var buffer = new byte[max];
            var read = 0;
            while (read < max)
            {
                var n = await stream.ReadAsync(buffer.AsMemory(read, max - read), cancellationToken);
                if (n == 0) break;
                read += n;
            }
            return read == 0 ? null : Encoding.UTF8.GetString(buffer, 0, read);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null; // the status line already decided success; an unreadable body is not worth failing over
        }
    }

    private async ValueTask<Stream> ConnectValidatedAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var host = context.DnsEndPoint.Host;
        IPAddress[] addresses = IPAddress.TryParse(host.Trim('[', ']'), out var literal)
            ? [literal]
            : await Dns.GetHostAddressesAsync(host, cancellationToken);

        if (!_options.AllowPrivateNetworks && (addresses.Length == 0 || addresses.Any(WebhookAddressRules.IsBlocked)))
            throw new WebhookTargetBlockedException($"'{host}' resolves to a non-public address.");

        Exception? last = null;
        foreach (var address in addresses)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (Exception ex)
            {
                socket.Dispose();
                last = ex;
            }
        }
        throw new HttpRequestException($"Could not connect to '{host}'.", last);
    }

    private static WebhookTargetBlockedException? FindBlocked(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException!)
        {
            if (e is WebhookTargetBlockedException blocked) return blocked;
            if (e.InnerException is null) break;
        }
        return null;
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];

    public void Dispose() => _client.Dispose();
}

/// <summary>Raised by the connect callback when a resolved address is not public.</summary>
public sealed class WebhookTargetBlockedException(string message) : Exception(message);
