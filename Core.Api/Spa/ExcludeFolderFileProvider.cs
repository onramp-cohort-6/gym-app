using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Core.Api.Spa;

/// <summary>
/// Wraps a file provider and hides one top-level folder from it. The SPA is served from
/// <c>wwwroot</c>, and <c>wwwroot/uploads</c> is where <c>FileStorage:Provider=Local</c> writes user
/// files; serving the whole of <c>wwwroot</c> would publish every upload by URL. Anything at or below
/// the hidden folder looks like a missing file, whatever the casing of the request path.
/// </summary>
internal sealed class ExcludeFolderFileProvider(IFileProvider inner, string hiddenFolder) : IFileProvider
{
    public IFileInfo GetFileInfo(string subpath) =>
        IsHidden(subpath) ? new NotFoundFileInfo(subpath) : inner.GetFileInfo(subpath);

    public IDirectoryContents GetDirectoryContents(string subpath) =>
        IsHidden(subpath) ? NotFoundDirectoryContents.Singleton : inner.GetDirectoryContents(subpath);

    public IChangeToken Watch(string filter) => inner.Watch(filter);

    private bool IsHidden(string subpath)
    {
        var first = subpath.TrimStart('/', '\\').Split(['/', '\\'], 2)[0];
        return string.Equals(first, hiddenFolder, StringComparison.OrdinalIgnoreCase);
    }
}
