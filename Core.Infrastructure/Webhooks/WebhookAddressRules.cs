using System.Net;
using System.Net.Sockets;

namespace Core.Infrastructure.Webhooks;

/// <summary>
/// The single definition of "an address a webhook may never be sent to": everything that is not a normal public
/// unicast address. Used when a URL is saved (after DNS resolution) and again on every connection a delivery opens.
/// </summary>
public static class WebhookAddressRules
{
    /// <summary>True when <paramref name="address"/> is loopback, private, link-local (incl. the cloud metadata address
    /// 169.254.169.254), carrier-grade NAT, documentation, benchmarking, multicast, broadcast, unspecified or otherwise reserved.</summary>
    public static bool IsBlocked(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            return IsBlocked(address.MapToIPv4());

        if (address.AddressFamily == AddressFamily.InterNetwork)
            return IsBlockedV4(address.GetAddressBytes());

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.IPv6None) || address.Equals(IPAddress.IPv6Any))
                return true;
            var b = address.GetAddressBytes();
            // fe80::/10 link-local, fec0::/10 site-local (deprecated), fc00::/7 unique-local, ff00::/8 multicast
            if (b[0] == 0xfe && (b[1] & 0xc0) is 0x80 or 0xc0) return true;
            if ((b[0] & 0xfe) == 0xfc) return true;
            if (b[0] == 0xff) return true;
            // 2001:db8::/32 documentation
            if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0d && b[3] == 0xb8) return true;
            // 64:ff9b::/96 NAT64 and 2002::/16 6to4 embed an IPv4 address: judge that address.
            if (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xff && b[3] == 0x9b && b[4..12].All(x => x == 0))
                return IsBlockedV4(b[12..16]);
            if (b[0] == 0x20 && b[1] == 0x02)
                return IsBlockedV4(b[2..6]);
            // ::/8 (includes IPv4-compatible ::a.b.c.d), 100::/64 discard-only
            if (b[0] == 0x00) return true;
            if (b[0] == 0x01 && b[1] == 0x00 && b[2..8].All(x => x == 0)) return true;
            return false;
        }

        return true; // unknown address family: refuse
    }

    private static bool IsBlockedV4(byte[] b) =>
        b[0] == 0                                           // 0.0.0.0/8 "this network"
        || b[0] == 10                                       // 10.0.0.0/8
        || (b[0] == 100 && (b[1] & 0xc0) == 64)             // 100.64.0.0/10 carrier-grade NAT
        || b[0] == 127                                      // loopback
        || (b[0] == 169 && b[1] == 254)                     // link-local, cloud metadata
        || (b[0] == 172 && (b[1] & 0xf0) == 16)             // 172.16.0.0/12
        || (b[0] == 192 && b[1] == 0 && b[2] == 0)          // 192.0.0.0/24 IETF protocol assignments
        || (b[0] == 192 && b[1] == 0 && b[2] == 2)          // 192.0.2.0/24 documentation
        || (b[0] == 192 && b[1] == 168)                     // 192.168.0.0/16
        || (b[0] == 198 && (b[1] & 0xfe) == 18)             // 198.18.0.0/15 benchmarking
        || (b[0] == 198 && b[1] == 51 && b[2] == 100)       // documentation
        || (b[0] == 203 && b[1] == 0 && b[2] == 113)        // documentation
        || b[0] >= 224;                                     // multicast, reserved, broadcast
}
