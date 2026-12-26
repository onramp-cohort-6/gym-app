# M11.1 spike: Langfuse from .NET

Sends one trace (a chat call and an embedding call through OpenRouter, with Microsoft.Extensions.AI) to Langfuse over
OpenTelemetry. It is not part of the solution and is not shipped.

## Run

The keys come from environment variables. With the team's Infisical `dev` environment (map the names it uses):

```bash
cd spikes/M11.1-langfuse
infisical run --env=dev -- sh -c 'OpenRouter__ApiKey="$OpenRouter__ApiKey_Ali" \
  Langfuse__PublicKey="$Langfuse__PublicKey_dev" Langfuse__SecretKey="$Langfuse__SecretKey_dev" dotnet run'
```

`Langfuse__BaseUrl` is also read. `OpenRouter__ChatModel` and `OpenRouter__EmbeddingModel` replace the default
models (`openai/gpt-4o-mini`, `openai/text-embedding-3-small`). It exits with 1 when the embedding call or the export
fails.

## Findings (2026-12-24)

- Langfuse takes OTLP over HTTP (`/api/public/otel/v1/traces`, Basic auth with the two keys), not gRPC.
- `UseOpenTelemetry` of Microsoft.Extensions.AI gives the model and the token counts. The cost does not come with it:
  OpenRouter returns `usage.cost`, which the OpenAI types do not expose, so a pipeline policy reads it and sets
  `gen_ai.usage.cost`.
- Read back: a `GENERATION` with `usageDetails` (input 27, output 20, reasoning 279) and `costDetails.total`.
  The model was a free one, so the cost is 0.
- Langfuse Cloud removed its v3 read API. Read with `GET /api/public/v2/observations?traceId=...`.
- **Not confirmed: embeddings.** The account has no credits (HTTP 402 on paid models), and both free embedding models
  answered HTTP 400 "DEGRADED function cannot be invoked". The call is traced, as an error. So the vector size for
  the HNSW index is still open.
- `EnableSensitiveData` sends the prompt and the answer to Langfuse. Here they are fixed test sentences. The product
  must decide that on purpose.
