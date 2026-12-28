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

## Findings (2026-12-24, embeddings 2026-12-27)

- Langfuse takes OTLP over HTTP (`/api/public/otel/v1/traces`, Basic auth with the two keys), not gRPC.
- `UseOpenTelemetry` of Microsoft.Extensions.AI gives the model and the token counts. The cost does not come with it:
  OpenRouter returns `usage.cost`, which the OpenAI types do not expose, so a pipeline policy reads it and sets
  `gen_ai.usage.cost`.
- Read back: each call is one observation (`GENERATION` for chat, `EMBEDDING` for embeddings) with `usageDetails` and
  `costDetails.total`, and no error.
- Langfuse Cloud removed its v3 read API. Read with `GET /api/public/v2/observations?traceId=...`.
- Embeddings work through OpenRouter (2026-12-27, two short sentences, English and Arabic, in each run; chat model
  `openai/gpt-4o-mini`):

  | Embedding model | Vector size | Embedding tokens | Embedding cost (USD) | Chat tokens in / out | Chat cost (USD) |
  |---|---|---|---|---|---|
  | `openai/text-embedding-3-small` | 1536 | 36 | 0.00000072 | 18 / 21 | 0.0000153 |
  | `baai/bge-m3` | 1024 | 24 | 0.00000024 | 18 / 20 | 0.0000147 |

- A pgvector HNSW index on the `vector` type takes at most 2000 dimensions. Both sizes fit. The final model is chosen
  in #182.
- `EnableSensitiveData` sends the prompt and the answer to Langfuse. Here they are fixed test sentences. The product
  must decide that on purpose.
