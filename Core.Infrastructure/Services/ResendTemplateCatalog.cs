using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Services;

/// <summary>Reads <c>GET https://api.resend.com/templates</c> with the key stored on the <c>resend-email</c> row.</summary>
public sealed class ResendTemplateCatalog(
    IHttpClientFactory httpClientFactory,
    IAppIntegrationSettingsProvider settingsProvider,
    ILogger<ResendTemplateCatalog> logger) : IResendTemplateCatalog
{
    private const string Url = "https://api.resend.com/templates";

    public async Task<ResendTemplateList> ListAsync(CancellationToken cancellationToken = default)
    {
        var credential = await settingsProvider.GetAsync("resend-email", cancellationToken);
        if (credential is null || string.IsNullOrWhiteSpace(credential.Secret))
            return new ResendTemplateList([], "Save an enabled Resend API key first.");

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential.Secret);
            using var response = await httpClientFactory.CreateClient().SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                // Only the status goes to the admin (and the log): never the key, never provider text.
                logger.LogWarning("Resend template list refused — Status={Status}", (int)response.StatusCode);
                return new ResendTemplateList([],
                    response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden
                        ? "This API key is not allowed to list templates (a sending-only key cannot). Add templates by alias instead."
                        : $"Resend answered {(int)response.StatusCode} when listing templates.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var array = doc.RootElement.ValueKind == JsonValueKind.Array
                ? doc.RootElement
                : doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array ? data : default;

            var templates = new List<ResendTemplateInfo>();
            if (array.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in array.EnumerateArray())
                {
                    var id = Text(item, "id");
                    if (id is null) continue;
                    templates.Add(new ResendTemplateInfo(id, Text(item, "alias"), Text(item, "name")));
                }
            }

            return new ResendTemplateList(
                templates.OrderBy(t => t.Name ?? t.Alias ?? t.Id, StringComparer.OrdinalIgnoreCase).ToList(), null);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Resend template list failed");
            return new ResendTemplateList([], "Could not reach Resend to list templates.");
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;
}
