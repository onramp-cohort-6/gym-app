using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Infrastructure.FileStorage;

namespace Core.Api.Spa;

/// <summary>
/// Serves the files the <c>Local</c> storage provider wrote, at <c>FileStorage:Local:BaseUrl</c>, and nothing else.
/// This is a dedicated mapping, separate from the client static files (which keep <c>wwwroot/uploads</c> hidden):
/// only the configured <c>BasePath</c> folder is exposed, only flat <c>.webp</c> names that the upload handlers
/// generate, no directory browsing, and no other file type or sub-folder, whatever the request path.
/// </summary>
internal static class LocalUploadsHosting
{
    /// <summary>Whether the <c>Local</c> provider is the one in use (the default).</summary>
    public static bool IsLocalProvider(IConfiguration configuration) =>
        !string.Equals(configuration["FileStorage:Provider"], "Cloudflare", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Adds the uploads mapping when <c>FileStorage:Provider</c> is <c>Local</c>. Call it next to the client files,
    /// before authentication: uploaded images are public by URL, like the avatar URLs stored on users.
    /// </summary>
    public static void UseLocalUploads(this WebApplication app)
    {
        if (!IsLocalProvider(app.Configuration)) return;

        var local = app.Services.GetRequiredService<IOptions<FileStorageOptions>>().Value.Local;
        var requestPath = "/" + local.BaseUrl.Trim('/');
        if (requestPath == "/" || !local.BaseUrl.StartsWith('/')) return; // a base URL that is not a root-relative path is not servable

        var basePath = Path.GetFullPath(local.BasePath);
        Directory.CreateDirectory(basePath);

        var contentTypes = new FileExtensionContentTypeProvider();
        contentTypes.Mappings.Clear();
        contentTypes.Mappings[".webp"] = "image/webp";

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new OwnedFilesFileProvider(new PhysicalFileProvider(basePath)),
            RequestPath = requestPath,
            ContentTypeProvider = contentTypes,
            ServeUnknownFileTypes = false,
            OnPrepareResponse = context =>
            {
                context.Context.Response.Headers.CacheControl = "public, max-age=86400";
                context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            },
        });
    }

    /// <summary>Shows only files whose name is exactly what the upload handlers generate, directly inside the base folder.</summary>
    private sealed class OwnedFilesFileProvider(IFileProvider inner) : IFileProvider
    {
        public IFileInfo GetFileInfo(string subpath)
        {
            var name = subpath.TrimStart('/', '\\');
            return StorageUrlOwnership.OwnedFileName().IsMatch(name)
                ? inner.GetFileInfo(name)
                : new NotFoundFileInfo(subpath);
        }

        public IDirectoryContents GetDirectoryContents(string subpath) => NotFoundDirectoryContents.Singleton;

        public Microsoft.Extensions.Primitives.IChangeToken Watch(string filter) => inner.Watch(filter);
    }
}
