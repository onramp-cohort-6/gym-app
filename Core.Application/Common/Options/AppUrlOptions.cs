namespace Core.Application.Common.Options;

/// <summary>Where the frontend actually lives — used to build links sent in emails (invite
/// links today; nothing else yet). Defaults to the Vite dev server so local dev works with no
/// configuration.</summary>
public sealed class AppUrlOptions
{
    public string FrontendBaseUrl { get; init; } = "http://localhost:5173";
}
