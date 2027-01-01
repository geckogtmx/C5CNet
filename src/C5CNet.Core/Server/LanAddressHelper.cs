using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace C5CNet.Core.Server;

/// <summary>
/// Discovers and filters RFC 1918 private IPv4 LAN addresses for read-only local network display.
/// </summary>
public static class LanAddressHelper
{
    /// <summary>
    /// Returns <see langword="true"/> only for RFC 1918 private IPv4 addresses
    /// (<c>10.0.0.0/8</c>, <c>172.16.0.0/12</c>, <c>192.168.0.0/16</c>).
    /// Excludes loopback, link-local (<c>169.254.x.x</c>), multicast, and public addresses.
    /// </summary>
    public static bool IsPrivateIpv4(IPAddress? address)
    {
        if (address is null || address.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }

        var bytes = address.GetAddressBytes();
        return bytes[0] == 10 ||
               (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
               (bytes[0] == 192 && bytes[1] == 168);
    }

    /// <summary>
    /// Filters a sequence of <see cref="IPAddress"/> values to distinct RFC 1918 private IPv4 addresses.
    /// </summary>
    public static IReadOnlyList<IPAddress> FilterPrivateIpv4(IEnumerable<IPAddress> addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);

        return addresses
            .Where(IsPrivateIpv4)
            .Distinct()
            .ToArray();
    }

    /// <summary>
    /// Returns all active RFC 1918 private IPv4 addresses on operational non-loopback interfaces.
    /// </summary>
    public static IReadOnlyList<IPAddress> GetPrivateIpv4Addresses()
    {
        var candidates = NetworkInterface.GetAllNetworkInterfaces()
            .Where(nic => nic.OperationalStatus == OperationalStatus.Up &&
                          nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(nic => nic.GetIPProperties().UnicastAddresses)
            .Select(ua => ua.Address);

        return FilterPrivateIpv4(candidates);
    }

    /// <summary>
    /// Picks a preferred private IPv4 address (<c>192.168.x.x</c> first, then <c>10.x.x.x</c>, then <c>172.16-31.x.x</c>).
    /// </summary>
    public static IPAddress? GetPreferredPrivateIpv4() =>
        SelectPreferredPrivateIpv4(GetPrivateIpv4Addresses());

    /// <summary>
    /// Pure selection helper over an address list for deterministic testing.
    /// </summary>
    public static IPAddress? SelectPreferredPrivateIpv4(IEnumerable<IPAddress> addresses)
    {
        var filtered = FilterPrivateIpv4(addresses);
        return filtered
            .OrderBy(ip => ip.GetAddressBytes()[0] switch
            {
                192 => 0,
                10 => 1,
                _ => 2
            })
            .FirstOrDefault();
    }
}
