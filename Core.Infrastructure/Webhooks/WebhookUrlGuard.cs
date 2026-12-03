using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;

namespace Core.Infrastructure.Webhooks;

/// <summary>Configure-time SSRF check; see <see cref="IWebhookUrlGuard"/>. The send-time counterpart is <see cref="WebhookSender"/>.</summary>
public sealed class WebhookUrlGuard(IOptions<WebhookOptions> options) : IWebhookUrlGuard
{
    private static readonly string[] BlockedHostSuffixes = [".localhost", ".local", ".internal", ".localdomain", ".home.arpa"];
    private static readonly string[] BlockedHosts = ["localhost", "metadata.google.internal", "metadata"];

    public async Task<Result> ValidateAsync(string url, CancellationToken cancellationToken = default)
    {
        var syntax = CheckSyntax(url, options.Value, out var uri);
        if (syntax is not null)
            return Result.Failure(Error.Validation("Webhook.UrlInvalid", syntax, Field(syntax)));

        if (options.Value.AllowPrivateNetworks)
            return Result.Success();

        IPAddress[] addresses;
        if (IPAddress.TryParse(uri!.Host.Trim('[', ']'), out var literal))
        {
            addresses = [literal];
        }
        else
        {
            try
            {
                addresses = await Dns.GetHostAddressesAsync(uri.IdnHost, cancellationToken);
            }
            catch (Exception ex) when (ex is SocketException or ArgumentException)
            {
                const string message = "The host name could not be resolved.";
                return Result.Failure(Error.Validation("Webhook.UrlInvalid", message, Field(message)));
            }
        }

        if (addresses.Length == 0 || addresses.Any(WebhookAddressRules.IsBlocked))
        {
            const string message = "The URL points to a private, local or otherwise non-public address, which is not allowed.";
            return Result.Failure(Error.Validation("Webhook.UrlBlocked", message, Field(message)));
        }

        return Result.Success();
    }

    /// <summary>Everything that can be decided without DNS. Returns the problem, or null when the URL is acceptable.</summary>
    internal static string? CheckSyntax(string url, WebhookOptions options, out Uri? uri)
    {
        uri = null;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed))
            return "Enter a full URL, for example https://example.com/webhooks.";
        if (parsed.Scheme != Uri.UriSchemeHttps && !(options.AllowInsecureHttp && parsed.Scheme == Uri.UriSchemeHttp))
            return options.AllowInsecureHttp ? "The URL must start with https:// or http://." : "The URL must start with https://.";
        if (!string.IsNullOrEmpty(parsed.UserInfo))
            return "The URL must not contain a user name or password.";
        if (parsed.Port is <= 0 or > 65535)
            return "The URL has an invalid port.";

        if (!options.AllowPrivateNetworks)
        {
            var host = parsed.Host.Trim('[', ']').TrimEnd('.').ToLowerInvariant();
            if (BlockedHosts.Contains(host) || BlockedHostSuffixes.Any(host.EndsWith))
                return "That host name is local and cannot be used.";
            // Single-label names ("intranet") only ever resolve inside a private network.
            if (!host.Contains('.') && !host.Contains(':') && !IPAddress.TryParse(host, out _))
                return "That host name is local and cannot be used.";
        }

        uri = parsed;
        return null;
    }

    private static Dictionary<string, string[]> Field(string message) => new() { ["url"] = [message] };
}
