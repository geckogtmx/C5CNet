using System.Net;

namespace C5CNet.Core.Telemetry;

/// <summary>
/// Restricts telemetry gRPC endpoints to loopback hosts (<c>127.0.0.1</c>,
/// <c>localhost</c>, or <c>::1</c>) by default.
/// </summary>
public static class LoopbackGuard
{
    public static bool IsLoopbackHost(string? host, bool allowNonLoopback = false)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        if (allowNonLoopback)
        {
            return true;
        }

        var normalized = Unbracket(host.Trim());
        if (string.Equals(normalized, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (IPAddress.TryParse(normalized, out var ip))
        {
            return ip.Equals(IPAddress.Loopback) || ip.Equals(IPAddress.IPv6Loopback);
        }

        return false;
    }

    public static string ValidateHost(string? host, bool allowNonLoopback = false)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new ArgumentException("Telemetry host cannot be empty.", nameof(host));
        }

        var normalized = Unbracket(host.Trim());
        if (!IsLoopbackHost(normalized, allowNonLoopback))
        {
            throw new ArgumentException(
                $"Host '{normalized}' is rejected because only loopback hosts (127.0.0.1, localhost, ::1) are allowed by default.",
                nameof(host));
        }

        return normalized;
    }

    public static Uri BuildGrpcUri(string? host, int port, bool allowNonLoopback = false)
    {
        if (port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(port), port, "Port must be between 1 and 65535.");
        }

        var validHost = ValidateHost(host, allowNonLoopback);
        return new UriBuilder("http", validHost, port).Uri;
    }

    private static string Unbracket(string value)
        => value.Length >= 2 && value[0] == '[' && value[^1] == ']'
            ? value[1..^1]
            : value;
}
