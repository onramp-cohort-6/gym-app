using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace Core.Test.Infrastructure;

/// <summary>
/// A tiny SignalR client for tests (JSON protocol over a WebSocket, no negotiate, token in the query string like the
/// apps): it stands in for a phone. Events the server pushes are queued with the time they arrived.
/// </summary>
internal sealed class HubTestClient : IAsyncDisposable
{
    private const char Separator = '\u001e';
    private readonly ClientWebSocket _socket = new();
    private readonly Channel<(string Target, JsonElement Argument, DateTimeOffset At)> _events = Channel.CreateUnbounded<(string, JsonElement, DateTimeOffset)>();
    private readonly CancellationTokenSource _cts = new();
    private Task _reader = Task.CompletedTask;

    /// <summary>Completes when the connection has closed (the hub aborted it, or the test is over).</summary>
    public Task Closed => _reader;

    public static async Task<HubTestClient> ConnectAsync(Uri apiBase, string accessToken)
    {
        var client = new HubTestClient();
        var url = new UriBuilder(apiBase) { Scheme = "ws", Path = "/api/v1/hubs/notifications", Query = $"access_token={Uri.EscapeDataString(accessToken)}" }.Uri;
        await client._socket.ConnectAsync(url, client._cts.Token);
        await client.SendFrameAsync("""{"protocol":"json","version":1}""");
        var handshake = await client.ReadFrameAsync();
        if (handshake != "{}")
            throw new InvalidOperationException($"Hub handshake failed: {handshake}");
        client._reader = Task.Run(client.ReadLoopAsync);
        return client;
    }

    /// <summary>The next event, or null when none arrives within <paramref name="timeout"/>.</summary>
    public async Task<(string Target, JsonElement Argument, DateTimeOffset At)?> NextEventAsync(TimeSpan timeout, string? target = null)
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            while (true)
            {
                var item = await _events.Reader.ReadAsync(cts.Token);
                if (target is null || item.Target == target)
                    return item;
            }
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    private Task SendFrameAsync(string json) =>
        _socket.SendAsync(Encoding.UTF8.GetBytes(json + Separator), WebSocketMessageType.Text, true, _cts.Token);

    private async Task<string> ReadFrameAsync()
    {
        var buffer = new byte[8192];
        var text = new StringBuilder();
        while (true)
        {
            var result = await _socket.ReceiveAsync(buffer, _cts.Token);
            if (result.MessageType == WebSocketMessageType.Close)
                throw new WebSocketException("The hub closed the connection.");
            text.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
            if (result.EndOfMessage && text.Length > 0 && text[^1] == Separator)
                return text.ToString(0, text.Length - 1);
        }
    }

    private async Task ReadLoopAsync()
    {
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                // One WebSocket message can hold several frames; the first is enough for these tests' single events.
                foreach (var frame in (await ReadFrameAsync()).Split(Separator))
                {
                    using var doc = JsonDocument.Parse(frame);
                    if (doc.RootElement.GetProperty("type").GetInt32() != 1)
                        continue;
                    var arguments = doc.RootElement.GetProperty("arguments");
                    _events.Writer.TryWrite((doc.RootElement.GetProperty("target").GetString()!, arguments[0].Clone(), DateTimeOffset.UtcNow));
                }
            }
        }
        catch (Exception)
        {
            // Closed or cancelled: the test is over.
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync();
        _socket.Dispose();
        await _reader;
    }
}
