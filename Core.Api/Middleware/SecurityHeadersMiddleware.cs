using Core.Api.Spa;

namespace Core.Api.Middleware;

// A middleware is a class that plugs into the HTTP pipeline.
// Every request passes through it on the way IN, and every response passes through it on the way OUT.
// This one's only job is to attach three security headers to every response the API sends,
// regardless of whether the response is 200, 401, 429, or 500.
public sealed class SecurityHeadersMiddleware(RequestDelegate next, bool clientIsServed = false)
// RequestDelegate is a pointer to the NEXT middleware in the pipeline.
// Calling next(context) means: "I'm done, pass this request along to whoever comes after me."
// If you never call next(context), the request stops here — nothing else in the pipeline runs.
// The primary constructor (C# 12 syntax) automatically stores `next` as a field.
{
    // ASP.NET Core calls InvokeAsync automatically for every incoming HTTP request.
    // `context` is the full request/response object — headers, body, user, cookies, everything.
    public async Task InvokeAsync(HttpContext context)
    {
        // Tells the browser: never guess the content type of a response — always trust what the server says.
        // Without this, if a browser receives a file the server claims is "text/plain" but looks like JavaScript,
        // it might execute it anyway (MIME sniffing). This header disables that behavior.
        // Protects against: attackers uploading disguised files that the browser decides to execute as scripts.
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";

        // Tells the browser: this page is never allowed to be loaded inside an <iframe> on any other website.
        // Without this, an attacker can embed your login page in an invisible iframe on their site,
        // overlay fake UI on top, and trick users into clicking your real buttons without knowing it (clickjacking).
        // DENY = nobody can frame this page. SAMEORIGIN = only your own domain can. DENY is stricter.
        context.Response.Headers["X-Frame-Options"] = "DENY";

        // Tells the browser: when the user navigates from your app to an external website,
        // do NOT include a Referer header telling that site which URL the user came from.
        // Without this, URLs like /reset-password?token=abc or /users/123 leak to third-party sites
        // through the Referer header that browsers send automatically on every navigation.
        context.Response.Headers["Referrer-Policy"] = "no-referrer";

        // API responses are JSON, never documents: forbid framing/scripting outright, and keep
        // token-bearing auth responses out of any shared or browser cache. Swagger UI (dev/staging)
        // needs scripts, so the strict CSP skips it.
        var path = context.Request.Path;
        if (clientIsServed && !SpaHosting.IsServerPath(path))
        {
            // The React client (index.html and its assets) is served by this app too: a document needs
            // scripts and styles, so it gets the same policy as Core.Client/nginx/security-headers.inc.
            context.Response.Headers["Content-Security-Policy"] = SpaHosting.ClientContentSecurityPolicy;
        }
        else if (!path.StartsWithSegments("/swagger"))
        {
            context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        }
        // Every API response is per-user data (profile, sessions, keys, exports): never store it in a shared or browser cache.
        if (path.StartsWithSegments("/api"))
        {
            context.Response.Headers["Cache-Control"] = "no-store";
        }

        // Hand off to the next middleware in the pipeline (CorrelationIdMiddleware, then auth, then the controller...).
        // The three headers are already attached to the response object at this point.
        // When the controller eventually writes a response, these headers go out with it.
        await next(context);
    }
}
