using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Core.Test.Infrastructure;

/// <summary>One request the <see cref="FakeWebhookReceiver"/> got.</summary>
public sealed record ReceivedWebhook(string Method, string Path, IReadOnlyDictionary<string, string> Headers, string Body);

/// <summary>What the <see cref="FakeWebhookReceiver"/> answers: a status code, an optional delay and an optional redirect target.</summary>
public sealed record FakeResponse(int Status = 200, TimeSpan? Delay = null, string? Location = null);

/// <summary>
/// A real HTTP server on a loopback port that records every request it receives and answers with a scriptable response —
/// the "customer endpoint" of the webhook tests. The response is chosen by the 1-based request number, so a test can script
/// "fail twice, then succeed".
/// </summary>
public sealed class FakeWebhookReceiver : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly CancellationTokenSource _stop = new();
    private int _count;

    /// <summary>Every request received so far, in arrival order.</summary>
    public ConcurrentQueue<ReceivedWebhook> Requests { get; } = new();

    /// <summary>Chooses the answer for the n-th request (1-based). Defaults to 200.</summary>
    public Func<int, FakeResponse> Respond { get; set; } = _ => new FakeResponse();

    /// <summary>The port the receiver listens on (loopback).</summary>
    public int Port { get; }

    /// <summary>The URL a webhook subscription should point to.</summary>
    public string Url => $"http://127.0.0.1:{Port}/hook";

    /// <summary>Starts listening on a free loopback port.</summary>
    public FakeWebhookReceiver()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        Port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
        _listener.Start();
        _ = Task.Run(AcceptLoopAsync);
    }

    private async Task AcceptLoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            HttpListenerContext context;
            try { context = await _listener.GetContextAsync(); }
            catch { return; }
            _ = Task.Run(() => HandleAsync(context));
        }
    }

    private async Task HandleAsync(HttpListenerContext context)
    {
        try
        {
            string body;
            using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                body = await reader.ReadToEndAsync();

            var headers = context.Request.Headers.AllKeys
                .Where(k => k is not null)
                .ToDictionary(k => k!, k => context.Request.Headers[k!] ?? string.Empty, StringComparer.OrdinalIgnoreCase);
            Requests.Enqueue(new ReceivedWebhook(context.Request.HttpMethod, context.Request.Url!.AbsolutePath, headers, body));

            var response = Respond(Interlocked.Increment(ref _count));
            if (response.Delay is { } delay)
                await Task.Delay(delay, _stop.Token);

            context.Response.StatusCode = response.Status;
            if (response.Location is not null)
                context.Response.Headers["Location"] = response.Location;
            var bytes = Encoding.UTF8.GetBytes(response.Status is >= 200 and < 300 ? "ok" : "receiver says no");
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        }
        catch
        {
            try { context.Response.Abort(); } catch { /* the client gave up (timeout test) */ }
        }
    }

    /// <summary>Stops the server.</summary>
    public void Dispose()
    {
        _stop.Cancel();
        try { _listener.Stop(); } catch { /* already stopped */ }
        _listener.Close();
    }
}
