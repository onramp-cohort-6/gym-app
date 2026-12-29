using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;
using Microsoft.Extensions.Options;

namespace Core.Infrastructure.Ai;

/// <summary>
/// Embeddings through OpenRouter's OpenAI-compatible endpoint. Errors name the status or the fault only, never the
/// key, the texts or the response body.
/// </summary>
public sealed class OpenRouterEmbeddingClient(IHttpClientFactory httpClientFactory, IOptions<OpenRouterOptions> options)
    : IEmbeddingClient
{
    private readonly OpenRouterOptions _options = options.Value;

    public string Model => _options.EmbeddingModel;

    public async Task<EmbeddingResponse> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            return EmbeddingResponse.Failed("OpenRouter:ApiKey is not set.");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl.TrimEnd('/')}/embeddings")
        {
            Content = JsonContent.Create(new Request(Model, texts, "float")),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        try
        {
            using var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return EmbeddingResponse.Failed($"HTTP {(int)response.StatusCode}");

            var body = await response.Content.ReadFromJsonAsync<Response>(cancellationToken);
            var tokens = body?.Usage?.PromptTokens ?? 0;
            var cost = body?.Usage?.Cost ?? 0;

            // The provider may answer out of order, so each vector is placed by its index.
            var vectors = new float[texts.Count][];
            foreach (var item in body?.Data ?? [])
            {
                if (item.Index >= 0 && item.Index < vectors.Length && item.Embedding?.Length == KnowledgeChunk.EmbeddingDimensions)
                    vectors[item.Index] = item.Embedding;
            }

            return vectors.Any(v => v is null)
                ? EmbeddingResponse.Failed("The answer lacks a vector of the expected size for every text.", tokens, cost)
                : new EmbeddingResponse(vectors, tokens, cost, null);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested
            && ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            return EmbeddingResponse.Failed(ex.GetType().Name);
        }
    }

    private sealed record Request(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("input")] IReadOnlyList<string> Input,
        [property: JsonPropertyName("encoding_format")] string EncodingFormat);

    private sealed record Response(
        [property: JsonPropertyName("data")] List<Item>? Data,
        [property: JsonPropertyName("usage")] Usage? Usage);

    private sealed record Item(
        [property: JsonPropertyName("index")] int Index,
        [property: JsonPropertyName("embedding")] float[]? Embedding);

    private sealed record Usage(
        [property: JsonPropertyName("prompt_tokens")] int PromptTokens,
        [property: JsonPropertyName("cost")] decimal Cost);
}
