using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Core.Api.OpenApi;

/// <summary>
/// Leaves the <c>servers</c> list out of <c>/openapi/v1.json</c>. ASP.NET fills it from the host that served
/// the document, so its value depends on who exported it (<c>localhost:5199</c> in CI, <c>localhost:7125</c> on a
/// developer's machine). Client generators copy it into generated code: the Dart client (S0.3) would embed that
/// address in every method and change all of them when the export host changes. Every path already starts with
/// <c>/api/v1</c>, and each client sets its base URL itself. Swagger UI, given no servers, uses the page's own
/// origin. Registered via <c>AddOpenApi</c> in Program.cs.
/// </summary>
internal sealed class NoServersDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Servers = null;
        return Task.CompletedTask;
    }
}
