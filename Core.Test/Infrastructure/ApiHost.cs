using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Core.Test.Infrastructure;

/// <summary>
/// Runs the REAL <c>Core.Api</c> <c>Program</c> (routing, JWT auth, controllers, result mapper, JSON
/// options, every pipeline behavior) on a loopback Kestrel port against the shared test database,
/// so a test talks to it with a plain <see cref="HttpClient"/>. The starter has no
/// <c>Microsoft.AspNetCore.Mvc.Testing</c> package, so the entry point is invoked directly and the
/// built <see cref="IHost"/> is captured from the hosting diagnostic source to stop it on dispose.
/// Configuration goes in through environment variables, set only while the host starts, so provider
/// switches (<c>Email__Provider</c>, ...) behave exactly as in a deployment. The application name is
/// pinned to <c>Core.Api</c> because MVC discovers controllers from it, and the test runner (not
/// Core.Api) is the entry assembly.
/// </summary>
internal sealed class ApiHost : IAsyncDisposable
{
    public const string JwtKey = "integration-test-jwt-signing-key-minimum-32-chars!";
    public const string JwtIssuer = "core-test";

    private static readonly SemaphoreSlim StartGate = new(1, 1);

    private readonly IHost _host;
    private readonly Task _run;

    public HttpClient Client { get; }

    /// <summary>The built host's root provider — for assertions that resolve
    /// services (e.g. which DI registration won) rather than call endpoints.</summary>
    public IServiceProvider Services => _host.Services;

    private ApiHost(IHost host, Task run, HttpClient client)
    {
        _host = host;
        _run = run;
        Client = client;
    }

    public static async Task<ApiHost> StartAsync(string connectionString, params (string Name, string Value)[] extraEnvironment)
    {
        await StartGate.WaitAsync();
        var env = new Dictionary<string, string>
        {
            ["ConnectionStrings__CoreDb"] = connectionString,
            ["Jwt__Key"] = JwtKey,
            ["Jwt__Issuer"] = JwtIssuer,
            ["Jwt__Audience"] = JwtIssuer,
            ["Serilog__MinimumLevel__Default"] = "Warning",
            ["Serilog__WriteTo__1__Args__path"] = Path.Combine(Path.GetTempPath(), "core-test-api-host", "log.txt"),
        };
        foreach (var (name, value) in extraEnvironment) env[name] = value;

        var capture = new HostCapture();
        using var subscription = DiagnosticListener.AllListeners.Subscribe(capture);
        try
        {
            var seededBefore = await ExecuteAsync(connectionString, $"SELECT COUNT(*) FROM {WorkspaceCreationRow}") > 0;
            foreach (var (name, value) in env) Environment.SetEnvironmentVariable(name, value);

            var port = FreePort();
            var url = $"http://127.0.0.1:{port}";
            var entryPoint = typeof(Core.Api.Controllers.MePolicyController).Assembly.EntryPoint
                ?? throw new InvalidOperationException("Core.Api has no entry point.");
            var run = Task.Run(() => (Task)entryPoint.Invoke(null, [new[] { "--urls", url, "--applicationName", "Core.Api" }])!);

            var client = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(30) };
            var deadline = DateTime.UtcNow.AddSeconds(60);
            while (true)
            {
                if (run.IsCompleted) await run;
                try
                {
                    if ((await client.GetAsync("/health")).IsSuccessStatusCode) break;
                }
                catch (HttpRequestException) { }
                if (DateTime.UtcNow > deadline) throw new TimeoutException("Core.Api did not start in time.");
                await Task.Delay(100);
            }

            // Startup seeds workspaceCreation = off. The database is shared and the other tests rely on
            // "no row = on", so take away a row this start created.
            if (!seededBefore)
                await ExecuteAsync(connectionString, $"DELETE FROM {WorkspaceCreationRow}");

            var host = capture.Host ?? throw new InvalidOperationException("The built host was not captured.");
            return new ApiHost(host, run, client);
        }
        finally
        {
            foreach (var name in env.Keys) Environment.SetEnvironmentVariable(name, null);
            StartGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _host.StopAsync(TimeSpan.FromSeconds(10));
        _host.Dispose();
        try
        {
            await _run.WaitAsync(TimeSpan.FromSeconds(10));
        }
        catch (OperationCanceledException)
        {
        }
    }

    private const string WorkspaceCreationRow = "\"FeatureSwitches\" WHERE \"Key\" = 'workspaceCreation' AND \"Level\" = 0";

    // A database that is not migrated yet has no table; there is then nothing to count or delete.
    private static async Task<long> ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        try
        {
            return await command.ExecuteScalarAsync() is long count ? count : 0;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return 0;
        }
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private sealed class HostCapture : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>
    {
        public IHost? Host { get; private set; }

        public void OnNext(DiagnosticListener listener)
        {
            if (listener.Name == "Microsoft.Extensions.Hosting") listener.Subscribe(this);
        }

        public void OnNext(KeyValuePair<string, object?> value)
        {
            if (value.Key == "HostBuilt" && value.Value is IHost host) Host = host;
        }

        public void OnCompleted() { }
        public void OnError(Exception error) { }
    }
}
