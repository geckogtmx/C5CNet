using System.Net;
using C5CNet.Core.Server;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class LanHelpersTests
{
    [Fact]
    public void FilterPrivateIpv4_KeepsOnlyRfc1918Addresses()
    {
        var inputs = new[]
        {
            IPAddress.Loopback,                      // 127.0.0.1 - excluded
            IPAddress.IPv6Loopback,                  // ::1 - excluded
            IPAddress.Parse("169.254.10.20"),        // link-local - excluded
            IPAddress.Parse("8.8.8.8"),              // public - excluded
            IPAddress.Parse("172.15.255.255"),       // just below 172.16.0.0/12 - excluded
            IPAddress.Parse("172.32.0.1"),           // just above 172.16.0.0/12 - excluded
            IPAddress.Parse("10.0.0.42"),            // RFC 1918 - kept
            IPAddress.Parse("172.16.5.10"),          // RFC 1918 - kept
            IPAddress.Parse("192.168.1.50"),         // RFC 1918 - kept
            IPAddress.Parse("192.168.1.50")          // duplicate - deduplicated
        };

        var result = LanAddressHelper.FilterPrivateIpv4(inputs);

        Assert.Equal(3, result.Count);
        Assert.Contains(IPAddress.Parse("10.0.0.42"), result);
        Assert.Contains(IPAddress.Parse("172.16.5.10"), result);
        Assert.Contains(IPAddress.Parse("192.168.1.50"), result);
    }

    [Fact]
    public void SelectPreferredPrivateIpv4_PrefersHomeLanSubnet()
    {
        var inputs = new[]
        {
            IPAddress.Parse("172.20.10.2"),
            IPAddress.Parse("10.0.0.5"),
            IPAddress.Parse("192.168.1.100")
        };

        var preferred = LanAddressHelper.SelectPreferredPrivateIpv4(inputs);

        Assert.Equal(IPAddress.Parse("192.168.1.100"), preferred);
    }

    [Fact]
    public void GenerateSvg_ReturnsInlineSvgWithoutNetworkCalls()
    {
        const string url = "http://192.168.1.50:8080/";

        var svg = QrCodeHelper.GenerateSvg(url);

        Assert.Contains("<svg", svg, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("viewBox=\"0 0 ", svg, StringComparison.Ordinal);
        Assert.Contains("</svg>", svg, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script", svg, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("192.168.1.50", svg, StringComparison.Ordinal);
    }

    [Fact]
    public void GenerateSvg_RejectsBlankPayload()
    {
        Assert.ThrowsAny<ArgumentException>(() => QrCodeHelper.GenerateSvg("   "));
    }
}
