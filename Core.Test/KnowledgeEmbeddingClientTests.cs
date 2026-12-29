using System.Net;
using System.Text;
using System.Text.Json;
using Core.Domain.Ai;
using Core.Infrastructure.Ai;
using Microsoft.Extensions.Options;
using Xunit;

namespace Core.Test;

/// <summary>The OpenRouter embedding client against a fake HTTP handler (#639). No network, no Docker.</summary>
public sealed class KnowledgeEmbeddingClientTests
{
    private sealed class Handler(HttpStatusCode status, string body) : HttpMessageHandler, IHttpClientFactory
    {
        public HttpRequestMessage? Request { get; private set; }

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }

    private static OpenRouterEmbeddingClient Client(Handler handler, string? apiKey = "test-key") =>
        new(handler, Options.Create(new OpenRouterOptions { ApiKey = apiKey, BaseUrl = "https://provider.test/v1/" }));

    private static string Answer(int dimensions, params int[] indexes) => JsonSerializer.Serialize(new
    {
        data = indexes.Select(i => new { index = i, embedding = Enumerable.Repeat((float)i, dimensions) }),
        usage = new { prompt_tokens = 7, cost = 0.00000024m },
    });

    /// <summary>Vectors are placed by their index, and tokens and cost come from the answer.</summary>
    [Fact]
    public async Task Reads_vectors_tokens_and_cost()
    {
        var handler = new Handler(HttpStatusCode.OK, Answer(KnowledgeChunk.EmbeddingDimensions, 1, 0));

        var response = await Client(handler).EmbedAsync(["a", "b"]);

        Assert.Equal([0f, 1f], response.Vectors!.Select(v => v[0]));
        Assert.Equal((7, 0.00000024m), (response.PromptTokens, response.CostUsd));
        Assert.Equal("https://provider.test/v1/embeddings", handler.Request!.RequestUri!.ToString());
        Assert.Equal("Bearer test-key", handler.Request.Headers.Authorization!.ToString());
    }

    /// <summary>A vector of the wrong size or a missing one fails the call but keeps what it cost.</summary>
    [Theory]
    [InlineData(3, 0, 1)]
    [InlineData(KnowledgeChunk.EmbeddingDimensions, 0, 0)]
    public async Task Wrong_answer_fails_with_its_cost(int dimensions, int first, int second)
    {
        var response = await Client(new Handler(HttpStatusCode.OK, Answer(dimensions, first, second))).EmbedAsync(["a", "b"]);

        Assert.Null(response.Vectors);
        Assert.Equal((7, 0.00000024m), (response.PromptTokens, response.CostUsd));
    }

    /// <summary>A refused call or a broken body is a failed result, not an exception, and the error holds no body text.</summary>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "secret detail")]
    [InlineData(HttpStatusCode.OK, "not json")]
    public async Task Provider_error_is_a_failed_result(HttpStatusCode status, string body)
    {
        var response = await Client(new Handler(status, body)).EmbedAsync(["a"]);

        Assert.Null(response.Vectors);
        Assert.DoesNotContain(body, response.Error);
    }

    /// <summary>Without a key nothing is sent.</summary>
    [Fact]
    public async Task Missing_key_sends_nothing()
    {
        var handler = new Handler(HttpStatusCode.OK, "{}");

        var response = await Client(handler, apiKey: null).EmbedAsync(["a"]);

        Assert.Null(response.Vectors);
        Assert.Null(handler.Request);
    }
}
