using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;

namespace Core.Api.Middleware;

/// <summary>
/// <c>Idempotency-Key</c> for POST actions marked <see cref="IdempotentAttribute"/> (S0.11): a repeat of the same request
/// replays the stored first answer (<c>Idempotent-Replayed: true</c>); another request under the key is 409 KeyReused; one
/// still running is 409 InProgress. Only 2xx answers are stored. Once the action has succeeded the key is never freed,
/// even if storing the answer fails. A replay is only given to a caller who still passes <see cref="ICallerContextService"/>.
/// Runs after authorization.
/// </summary>
public sealed class IdempotencyMiddleware(RequestDelegate next, ILogger<IdempotencyMiddleware> logger)
{
    private const string ReplayedHeader = "Idempotent-Replayed";

    public async Task InvokeAsync(
        HttpContext context, IIdempotencyStore store, IOptions<IdempotencyOptions> options, ICallerContextService callerContext)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<IdempotentAttribute>() is null
            || !HttpMethods.IsPost(context.Request.Method)
            || !context.Request.Headers.TryGetValue(IdempotentAttribute.HeaderName, out var header))
        {
            await next(context);
            return;
        }

        if (!Guid.TryParse(header.ToString(), out var key) || key == Guid.Empty)
        {
            await WriteErrorAsync(context, StatusCodes.Status422UnprocessableEntity,
                Error.Validation("Idempotency.KeyInvalid", "The Idempotency-Key header must be a UUID."));
            return;
        }

        // The JWT handler maps "sub" to NameIdentifier, so read either spelling (same as CurrentUserService).
        var subject = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(subject, out var userId) || !Guid.TryParse(context.User.FindFirst("workspace_id")?.Value, out var workspaceId))
        {
            if (context.User.Identity?.IsAuthenticated != true)
            {
                await next(context); // anonymous: no user and gym to scope a key to
                return;
            }

            // Authenticated but unreadable identity: never run unprotected by accident.
            await WriteErrorAsync(context, StatusCodes.Status401Unauthorized,
                Error.Unauthorized("Idempotency.IdentityRequired", "The caller could not be identified for an idempotent request."));
            return;
        }

        var maxBytes = Math.Max(1024, options.Value.MaxBodyBytes);
        var hash = await HashRequestAsync(context.Request, maxBytes, context.RequestAborted);
        if (hash is null)
        {
            await WriteErrorAsync(context, StatusCodes.Status413PayloadTooLarge,
                Error.Validation("Idempotency.BodyTooLarge", "The request body is too large for an idempotent request."));
            return;
        }

        var route = endpoint is RouteEndpoint re
            ? $"{context.Request.Method} {re.RoutePattern.RawText}"
            : $"{context.Request.Method} {context.Request.Path}";

        var claim = await store.TryBeginAsync(userId, workspaceId, route, key, hash, context.RequestAborted);
        switch (claim.Outcome)
        {
            case IdempotencyOutcome.Replay:
                // A first run is checked by the action's handler; a replay skips it, so check the live membership here.
                var caller = await callerContext.GetAsync(context.RequestAborted);
                if (caller.IsFailure)
                {
                    await WriteErrorAsync(context, StatusCodes.Status401Unauthorized, caller.Error);
                    return;
                }

                context.Response.StatusCode = claim.ResponseStatus;
                context.Response.ContentType = claim.ResponseContentType;
                context.Response.Headers[ReplayedHeader] = "true";
                await context.Response.Body.WriteAsync(claim.ResponseBody ?? [], context.RequestAborted);
                return;
            case IdempotencyOutcome.KeyReused:
                await WriteErrorAsync(context, StatusCodes.Status409Conflict,
                    Error.Conflict("Idempotency.KeyReused", "This Idempotency-Key was already used for a different request."));
                return;
            case IdempotencyOutcome.InProgress:
                await WriteErrorAsync(context, StatusCodes.Status409Conflict,
                    Error.Conflict("Idempotency.InProgress", "A request with this Idempotency-Key is still being processed."));
                return;
        }

        await RunAndStoreAsync(context, store, claim, maxBytes);
    }

    private async Task RunAndStoreAsync(HttpContext context, IIdempotencyStore store, IdempotencyClaim claim, int maxBytes)
    {
        var original = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        var keepClaim = false;
        try
        {
            await next(context);

            var status = context.Response.StatusCode;
            if (status is >= 200 and < 300 && buffer.Length <= maxBytes)
            {
                // The action has committed: from here the key must not be freed, or a retry would run it again.
                keepClaim = true;
                await StoreAnswerAsync(store, claim, status, context.Response.ContentType, buffer.ToArray());
            }
        }
        finally
        {
            context.Response.Body = original;
            if (!keepClaim)
            {
                // Failed, not storable or aborted: free the key so the client can retry it.
                await store.ReleaseAsync(claim.RecordId, claim.LeaseId, CancellationToken.None);
            }
        }

        buffer.Position = 0;
        await buffer.CopyToAsync(original, context.RequestAborted);
    }

    /// <summary>
    /// Stores the answer of an action that succeeded. A failure here is logged, not thrown: the client still gets the
    /// success, and the claim is held so repeats answer 409 InProgress instead of running the action again.
    /// </summary>
    private async Task StoreAnswerAsync(IIdempotencyStore store, IdempotencyClaim claim, int status, string? contentType, byte[] body)
    {
        try
        {
            await store.CompleteAsync(claim.RecordId, claim.LeaseId, status, contentType, body, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not store the idempotent answer of record {RecordId}; holding its key.", claim.RecordId);
            try
            {
                await store.HoldAsync(claim.RecordId, claim.LeaseId, CancellationToken.None);
            }
            catch (Exception holdEx)
            {
                logger.LogError(holdEx, "Could not hold record {RecordId}; a repeat may run again once the lease ends.", claim.RecordId);
            }
        }
    }

    /// <summary>SHA-256 over method, path, query and body, so another target or payload under the same key is a reuse. Null when the body exceeds the limit.</summary>
    private static async Task<string?> HashRequestAsync(HttpRequest request, int maxBytes, CancellationToken ct)
    {
        // No bufferLimit: it would throw (500) before the check below could answer 413.
        request.EnableBuffering(bufferThreshold: maxBytes);
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        sha.AppendData(Encoding.UTF8.GetBytes($"{request.Method}\n{request.Path}{request.QueryString}\n"));

        var chunk = new byte[4096];
        long total = 0;
        int read;
        while ((read = await request.Body.ReadAsync(chunk, ct)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                return null; // too large to hash
            }

            sha.AppendData(chunk, 0, read);
        }

        request.Body.Position = 0;
        return Convert.ToHexString(sha.GetHashAndReset());
    }

    private static Task WriteErrorAsync(HttpContext context, int status, Error error)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new BaseResponse { Status = false, Message = error.Message, Error = error }, context.RequestAborted);
    }
}
