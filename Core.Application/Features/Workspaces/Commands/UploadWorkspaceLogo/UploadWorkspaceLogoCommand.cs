using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.UploadWorkspaceLogo;

/// <summary>
/// Uploads (replaces) the logo of the caller's session workspace (<c>POST /workspaces/mine/logo</c>,
/// multipart). Goes through the same image pipeline as avatars (type, size and pixel checks, re-encoded
/// to WebP) and <c>IFileStorageService</c>. Platform admin or an Admin-level member. Returns the new logo URL.
/// </summary>
public sealed record UploadWorkspaceLogoCommand(
    Stream FileStream,
    string ContentType,
    long FileLength) : ICommand<string>;
