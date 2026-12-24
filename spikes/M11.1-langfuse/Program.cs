using System.ClientModel;
using System.ClientModel.Primitives;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

// M11.1 spike: one trace with a chat call and an embedding call through OpenRouter, sent to Langfuse.

const string Source = "GymHive.AiSpike";

var openRouterKey = Required("OpenRouter__ApiKey");
var publicKey = Required("Langfuse__PublicKey");
var secretKey = Required("Langfuse__SecretKey");
var langfuse = Required("Langfuse__BaseUrl").TrimEnd('/');
var chatModel = Environment.GetEnvironmentVariable("OpenRouter__ChatModel") ?? "openai/gpt-4o-mini";
var embeddingModel =
    Environment.GetEnvironmentVariable("OpenRouter__EmbeddingModel") ?? "openai/text-embedding-3-small";

var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{publicKey}:{secretKey}"));
var exportFailures = new ExportFailureListener();

using var activitySource = new ActivitySource(Source);
var tracerProvider = Sdk.CreateTracerProviderBuilder()
    .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("gymhive-ai-spike"))
    .AddSource(Source)
    .AddOtlpExporter(options =>
    {
        // Langfuse takes OTLP over HTTP only, not gRPC.
        options.Protocol = OtlpExportProtocol.HttpProtobuf;
        options.Endpoint = new Uri($"{langfuse}/api/public/otel/v1/traces");
        options.Headers = $"Authorization=Basic {basic},x-langfuse-ingestion-version=4";
    })
    .Build();

var clientOptions = new OpenAIClientOptions { Endpoint = new Uri("https://openrouter.ai/api/v1") };
clientOptions.AddPolicy(new CostPolicy(), PipelinePosition.PerCall);
var openRouter = new OpenAIClient(new ApiKeyCredential(openRouterKey), clientOptions);

using var chat = openRouter.GetChatClient(chatModel).AsIChatClient()
    .AsBuilder()
    .UseOpenTelemetry(sourceName: Source, configure: client => client.EnableSensitiveData = true)
    .Build();

using var embeddings = openRouter.GetEmbeddingClient(embeddingModel).AsIEmbeddingGenerator()
    .AsBuilder()
    .UseOpenTelemetry(sourceName: Source)
    .Build();

string traceId;
var embedded = false;
using (var root = activitySource.StartActivity("ai.spike") ?? throw new InvalidOperationException("No listener."))
{
    traceId = root.TraceId.ToString();

    var answer = await chat.GetResponseAsync("In one short sentence, why warm up before lifting?");
    Console.WriteLine($"chat      {chatModel}: {answer.Text}");
    Console.WriteLine($"tokens    in {answer.Usage?.InputTokenCount}, out {answer.Usage?.OutputTokenCount}");

    // A refused embedding must not lose the trace of the chat call.
    try
    {
        var vectors = await embeddings.GenerateAsync(
            ["The gym opens at 6 in the morning.", "يفتح النادي الساعة السادسة صباحاً."]);
        Console.WriteLine($"embedding {embeddingModel}: {vectors.Count} vectors of {vectors[0].Vector.Length}");
        Console.WriteLine($"tokens    {vectors.Usage?.InputTokenCount}");
        embedded = true;
    }
    catch (ClientResultException exception)
    {
        Console.Error.WriteLine($"embedding {embeddingModel} failed: {exception.Message}");
    }
}

var flushed = tracerProvider.ForceFlush(15_000);
tracerProvider.Dispose();
Console.WriteLine($"trace     {traceId}");
if (!flushed || exportFailures.Failed)
{
    Console.Error.WriteLine("The trace was not accepted by Langfuse.");
    return 1;
}

return embedded ? 0 : 1;

static string Required(string name) =>
    Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"Set the environment variable {name}.");

/// <summary>
/// OpenRouter puts the charge in <c>usage.cost</c>, which the OpenAI types do not expose, so it is read from the
/// HTTP answer. Activity.Current is then the span of the chat or embedding call.
/// </summary>
internal sealed class CostPolicy : PipelinePolicy
{
    public override void Process(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int currentIndex)
    {
        ProcessNext(message, pipeline, currentIndex);
        Record(message);
    }

    public override async ValueTask ProcessAsync(
        PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int currentIndex)
    {
        await ProcessNextAsync(message, pipeline, currentIndex);
        Record(message);
    }

    private static void Record(PipelineMessage message)
    {
        if (message.Response is not { IsError: false } response)
            return;

        using var json = JsonDocument.Parse(response.BufferContent().ToMemory());
        if (json.RootElement.TryGetProperty("usage", out var usage) && usage.TryGetProperty("cost", out var cost))
        {
            Activity.Current?.SetTag("gen_ai.usage.cost", cost.GetDouble());
            Console.WriteLine($"cost      {cost.GetDouble():0.##########}");
        }
        else
        {
            Console.Error.WriteLine("The answer carries no usage.cost.");
        }
    }
}

/// <summary>The exporter reports failures only on its event source.</summary>
internal sealed class ExportFailureListener : System.Diagnostics.Tracing.EventListener
{
    public bool Failed { get; private set; }

    protected override void OnEventSourceCreated(System.Diagnostics.Tracing.EventSource eventSource)
    {
        if (eventSource.Name == "OpenTelemetry-Exporter-OpenTelemetryProtocol")
            EnableEvents(eventSource, System.Diagnostics.Tracing.EventLevel.Error);
    }

    protected override void OnEventWritten(System.Diagnostics.Tracing.EventWrittenEventArgs eventData) =>
        Failed = true;
}
