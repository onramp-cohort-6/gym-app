using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Infrastructure.FileStorage;
using Core.Test.Infrastructure;
using SkiaSharp;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 1 file storage: the shared "is this URL ours" check, the delete-ownership rule of both
/// providers, and serving what the <c>Local</c> provider stores (real <c>Core.Api</c> over HTTP, <c>.webp</c> only).
/// </summary>
[Collection("Integration")]
public sealed class FileStorageTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string BaseUrl = "/uploads/avatars";

    private static string NewDir() => Path.Combine(Path.GetTempPath(), "core-test-storage-" + Guid.NewGuid().ToString("N"));

    private static LocalFileStorageService NewLocal(string basePath) =>
        new(Options.Create(new FileStorageOptions { Local = new LocalStorageOptions { BasePath = basePath, BaseUrl = BaseUrl } }),
            NullLogger<LocalFileStorageService>.Instance);

    private static byte[] WebpBytes()
    {
        using var bitmap = new SKBitmap(8, 8);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Webp, 80);
        return data.ToArray();
    }

    /// <summary>The ownership check accepts our own base URL plus one generated <c>.webp</c> name, whatever the base casing or trailing slash.</summary>
    [Theory]
    [InlineData("/uploads/avatars/abc_123.webp", "/uploads/avatars", "abc_123.webp")]
    [InlineData("/UPLOADS/Avatars/abc.webp", "/uploads/avatars/", "abc.webp")]
    [InlineData("https://cdn.example.com/files/integration_1-2.webp", "https://cdn.example.com/files/", "integration_1-2.webp")]
    public void Ownership_accepts_own_urls(string url, string baseUrl, string expectedName)
    {
        Assert.True(StorageUrlOwnership.TryGetOwnedFileName(url, baseUrl, out var name));
        Assert.Equal(expectedName, name);
    }

    /// <summary>Foreign hosts, traversal, nested paths, other extensions, query strings and empty values are never ours.</summary>
    [Theory]
    [InlineData(@"/uploads/avatars/..\..\x.webp")]
    [InlineData("/uploads/avatars/../x.webp")]
    [InlineData("/uploads/avatars/sub/x.webp")]
    [InlineData("/uploads/avatars/x.png")]
    [InlineData("/uploads/avatars/x.webp?y=1")]
    [InlineData("/uploads/avatars/.webp")]
    [InlineData("/uploads/avatarsx/x.webp")]
    [InlineData("/uploads/other/x.webp")]
    [InlineData("https://evil.example/uploads/avatars/x.webp")]
    [InlineData("https://evil.example/x.webp")]
    [InlineData("")]
    [InlineData("   ")]
    public void Ownership_rejects_foreign_urls(string url)
    {
        Assert.False(StorageUrlOwnership.TryGetOwnedFileName(url, BaseUrl, out _));
    }

    /// <summary>A crafted URL never deletes anything and never throws; the provider's own URL deletes its file.</summary>
    [Fact]
    public async Task Local_delete_only_removes_files_it_owns()
    {
        var dir = NewDir();
        var parent = Directory.CreateDirectory(Path.Combine(dir, "base"));
        var sibling = Path.Combine(dir, "x.webp");
        await File.WriteAllBytesAsync(sibling, [1]);
        var storage = NewLocal(parent.FullName);

        await using var stream = new MemoryStream(WebpBytes());
        var url = await storage.UploadAsync(stream, "keep_me.webp", "image/webp");
        Assert.Equal($"{BaseUrl}/keep_me.webp", url);

        foreach (var bad in new[] { @"/uploads/avatars/..\x.webp", "/uploads/avatars/../x.webp", "https://evil.example/keep_me.webp", "", "/uploads/avatars/keep_me.png" })
            await storage.DeleteAsync(bad);

        Assert.True(File.Exists(sibling));
        Assert.True(File.Exists(Path.Combine(parent.FullName, "keep_me.webp")));

        await storage.DeleteAsync(url);
        Assert.False(File.Exists(Path.Combine(parent.FullName, "keep_me.webp")));
        Assert.True(File.Exists(sibling));

        Directory.Delete(dir, recursive: true);
    }

    /// <summary>The Cloudflare provider refuses a URL outside its public base URL before any request is made (no network is touched).</summary>
    [Fact]
    public async Task Cloudflare_delete_ignores_foreign_urls_without_calling_r2()
    {
        const string settings = """{"accountId":"acc","bucketName":"b","accessKeyId":"k","publicBaseUrl":"https://cdn.example.com/files"}""";
        var storage = new CloudflareFileStorageService(new FakeSettings(new AppIntegrationCredential("s", true, settings)), NullLogger<CloudflareFileStorageService>.Instance);

        foreach (var bad in new[] { "https://evil.example/files/a.webp", "https://cdn.example.com/other/a.webp", "https://cdn.example.com/files/../a.webp", "https://cdn.example.com/files/a/b.webp", "" })
            await storage.DeleteAsync(bad); // would throw (unresolvable R2 host) if it tried to delete

        Assert.True(StorageUrlOwnership.TryGetOwnedFileName("https://cdn.example.com/files/a.webp", "https://cdn.example.com/files", out _));
    }

    /// <summary>A stored file is served at its returned URL as <c>image/webp</c>; a missing file, other types, sub-folders and traversal are 404.</summary>
    [Fact]
    public async Task Local_uploads_are_served_as_webp_only()
    {
        var dir = NewDir();
        Directory.CreateDirectory(Path.Combine(dir, "sub"));
        var storage = NewLocal(dir);
        await using (var stream = new MemoryStream(WebpBytes()))
        {
            var url = await storage.UploadAsync(stream, "avatar_1.webp", "image/webp");
            Assert.Equal($"{BaseUrl}/avatar_1.webp", url);
        }
        await File.WriteAllTextAsync(Path.Combine(dir, "notes.txt"), "secret");
        await File.WriteAllTextAsync(Path.Combine(dir, "evil.html"), "<script>1</script>");
        await File.WriteAllBytesAsync(Path.Combine(dir, "sub", "inner.webp"), WebpBytes());
        await File.WriteAllBytesAsync(Path.Combine(Path.GetDirectoryName(dir)!, "outside.webp"), WebpBytes());

        await using var api = await ApiHost.StartAsync(pg.ConnectionString,
            ("FileStorage__Provider", "Local"), ("FileStorage__Local__BasePath", dir), ("FileStorage__Local__BaseUrl", BaseUrl));

        var ok = await api.Client.GetAsync($"{BaseUrl}/avatar_1.webp");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("image/webp", ok.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", ok.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(WebpBytes().Length, (await ok.Content.ReadAsByteArrayAsync()).Length);

        foreach (var path in new[]
        {
            $"{BaseUrl}/missing.webp", $"{BaseUrl}/notes.txt", $"{BaseUrl}/evil.html", $"{BaseUrl}/sub/inner.webp",
            $"{BaseUrl}/", BaseUrl, $"{BaseUrl}/%2e%2e/outside.webp", $"{BaseUrl}/..%2foutside.webp", $"{BaseUrl}/..%5coutside.webp",
        })
        {
            var response = await api.Client.GetAsync(path);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{path} answered {(int)response.StatusCode}");
        }

        Directory.Delete(dir, recursive: true);
        File.Delete(Path.Combine(Path.GetTempPath(), "outside.webp"));
    }

    /// <summary>With the Cloudflare provider nothing is mapped at the local uploads URL.</summary>
    [Fact]
    public async Task Cloudflare_provider_does_not_serve_local_files()
    {
        var dir = NewDir();
        Directory.CreateDirectory(dir);
        await File.WriteAllBytesAsync(Path.Combine(dir, "a.webp"), WebpBytes());

        await using var api = await ApiHost.StartAsync(pg.ConnectionString,
            ("FileStorage__Provider", "Cloudflare"), ("FileStorage__Local__BasePath", dir), ("FileStorage__Local__BaseUrl", BaseUrl));

        var response = await api.Client.GetAsync($"{BaseUrl}/a.webp");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        Directory.Delete(dir, recursive: true);
    }

    private sealed class FakeSettings(AppIntegrationCredential? credential) : IAppIntegrationSettingsProvider
    {
        public Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult(credential);
    }
}
