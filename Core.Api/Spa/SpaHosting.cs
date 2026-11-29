using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.FileProviders;

namespace Core.Api.Spa;

/// <summary>Whether the API also serves the built React client (found in <c>wwwroot</c> at start-up).</summary>
/// <param name="Enabled"><c>true</c> when <c>wwwroot/index.html</c> exists.</param>
/// <param name="Files">The client files, with <c>wwwroot/uploads</c> hidden; <c>null</c> when not enabled.</param>
internal sealed record SpaState(bool Enabled, IFileProvider? Files);

/// <summary>
/// Serves the React client from the same app as the API: static files for the build output and an
/// <c>index.html</c> fallback for client-side routes. It is active only when <c>wwwroot/index.html</c>
/// exists, which is true for a published app (<c>dotnet publish</c> copies the client build there) and
/// false during development, where Vite serves the client and the API runs alone.
/// </summary>
internal static partial class SpaHosting
{
    /// <summary>Paths that belong to the server. A request under one of them is never answered with <c>index.html</c>.</summary>
    public static readonly string[] ServerPrefixes = ["/api", "/health", "/openapi", "/swagger", "/uploads"];

    /// <summary>
    /// Headers for client responses. Must stay equal to <c>Core.Client/nginx/security-headers.inc</c>
    /// (a test compares them). The API keeps its own, stricter <c>default-src 'none'</c> policy.
    /// </summary>
    public const string ClientContentSecurityPolicy = "frame-ancestors 'none'; base-uri 'self'; object-src 'none'";

    private const string IndexFile = "index.html";
    private const string UploadsFolder = "uploads";

    /// <summary>The build output folder. It holds files only, so a folder URL under it is not a client route either.</summary>
    private const string AssetsPrefix = "/assets";

    public static bool IsServerPath(PathString path) =>
        ServerPrefixes.Any(prefix => path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase));

    /// <summary>Looks for the client build in the web root. Never serves <c>wwwroot/uploads</c>.</summary>
    public static SpaState Detect(IWebHostEnvironment environment)
    {
        var webRoot = environment.WebRootPath;
        if (string.IsNullOrEmpty(webRoot) || !File.Exists(Path.Combine(webRoot, IndexFile)))
        {
            return new SpaState(false, null);
        }

        return new SpaState(true, new ExcludeFolderFileProvider(new PhysicalFileProvider(webRoot), UploadsFolder));
    }

    /// <summary>
    /// Adds the static files for the client. Call it before authentication so asset requests skip it.
    /// The default web-root provider is deliberately not used: it would expose <c>wwwroot/uploads</c>.
    /// </summary>
    public static void UseClientFiles(this WebApplication app, SpaState spa)
    {
        if (!spa.Enabled) return;

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = spa.Files,
            ServeUnknownFileTypes = false,
            OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = CacheControlFor(context.Context.Request.Path),
        });
    }

    /// <summary>
    /// Maps the <c>index.html</c> fallback for client routes (<c>/</c>, <c>/users/42</c>). GET and HEAD only,
    /// never for server paths or the assets folder, and never for a path that looks like a file (<c>/assets/missing.js</c> is a 404),
    /// so a typo in an API URL is a 404 and not a page that pretends to be the API.
    /// </summary>
    public static void MapClientFallback(this WebApplication app, SpaState spa)
    {
        if (!spa.Enabled) return;

        app.MapFallback(async context =>
        {
            var index = spa.Files!.GetFileInfo(IndexFile);
            if (IsServerPath(context.Request.Path)
                || context.Request.Path.StartsWithSegments(AssetsPrefix, StringComparison.OrdinalIgnoreCase)
                || !index.Exists)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.ContentLength = index.Length;
            if (HttpMethods.IsGet(context.Request.Method))
            {
                await context.Response.SendFileAsync(index);
            }
        }).WithMetadata(new HttpMethodMetadata([HttpMethods.Get, HttpMethods.Head]));
    }

    /// <summary>Hashed build output is cached for a year; everything else is revalidated on every use.</summary>
    private static string CacheControlFor(PathString path) =>
        HashedAsset().IsMatch(path.Value ?? string.Empty)
            ? "public, max-age=31536000, immutable"
            : "no-cache";

    [GeneratedRegex(@"^/assets/.+-[A-Za-z0-9_-]{8}\.[A-Za-z0-9]+$")]
    private static partial Regex HashedAsset();
}
