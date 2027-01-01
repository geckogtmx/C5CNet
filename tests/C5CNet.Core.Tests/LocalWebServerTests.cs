using System.Net;
using System.Net.Sockets;
using System.Text;
using C5CNet.Core.Server;
using C5CNet.Core.Telemetry;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class LocalWebServerTests
{
    private static HttpClient CreateClient(int port) =>
        new(new HttpClientHandler { UseProxy = false })
        {
            BaseAddress = new Uri($"http://127.0.0.1:{port}")
        };

    private static LocalServerStateDto CreateSampleState(string? playerName = "PilotOne") =>
        new(
            ConnectionState: nameof(ConnectionState.ConnectedLive),
            StatusDetail: "Streaming",
            Frame: new TelemetryFrame
            {
                ReceivedAtUtc = DateTimeOffset.UtcNow,
                Sequence = 42,
                Actor = new ActorDto(
                    PlayerName: playerName,
                    Locomotion: "Standing",
                    CrewRole: null,
                    SeatName: null,
                    OperatorMode: null,
                    UecBalance: 15000,
                    CrimeStat: 0,
                    LocationHierarchy: ["Stanton", "Crusader"],
                    Jurisdiction: "Crusader",
                    ArmisticeZone: true,
                    Health: new GaugeDto(100, 100),
                    Oxygen: new GaugeDto(100, 100),
                    Hunger: null,
                    Thirst: null,
                    BodyTemperatureC: null,
                    HeartRateBpm: null,
                    GravityG: null,
                    PressureAtm: null,
                    IntoxicationLevel: null,
                    ExternalTemperatureC: null,
                    AmbientRadiationRate: null,
                    BreathableAtmosphere: true,
                    TrackedContractTitle: null,
                    TrackedContractObjective: null)
            },
            ServerTimeUtc: DateTimeOffset.UtcNow);

    [Fact]
    public async Task GetRoot_Returns200()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"c5cnet-www-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            const string expectedHtml = "<!DOCTYPE html><html><body>C5CNet Test Shell</body></html>";
            await File.WriteAllTextAsync(Path.Combine(tempDir, "index.html"), expectedHtml);

            await using var server = new LocalWebServer(
                new LocalWebServerOptions { Port = 0, WwwRootPath = tempDir },
                () => CreateSampleState());

            var start = await server.StartAsync();
            Assert.True(start.IsListening);
            Assert.True(start.BoundPort > 0);

            using var http = CreateClient(start.BoundPort);
            var response = await http.GetAsync("/");
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(expectedHtml, body);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task PostAction_Returns405()
    {
        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState());

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);

        var postAction = await http.PostAsync("/api/action", new StringContent("{}", Encoding.UTF8, "application/json"));
        var putState = await http.PutAsync("/api/state", new StringContent("{}", Encoding.UTF8, "application/json"));
        var deleteRoot = await http.DeleteAsync("/");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, postAction.StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, putState.StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, deleteRoot.StatusCode);
    }

    [Fact]
    public async Task GetState_ContainsZeroPassphrase()
    {
        const string sentinelPassphrase = "SECRET-SC-PASSPHRASE-DO-NOT-LEAK";

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(playerName: $"Pilot-{sentinelPassphrase}"),
            sanitizer: json => json.Replace(sentinelPassphrase, "[REDACTED]", StringComparison.Ordinal));

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);

        var stateResponse = await http.GetAsync("/api/state");
        var stateJson = await stateResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, stateResponse.StatusCode);
        Assert.DoesNotContain(sentinelPassphrase, stateJson, StringComparison.Ordinal);
        Assert.DoesNotContain("passphrase", stateJson, StringComparison.OrdinalIgnoreCase);

        var passphraseRoute = await http.GetAsync("/api/passphrase");
        Assert.Equal(HttpStatusCode.NotFound, passphraseRoute.StatusCode);
    }

    [Fact]
    public async Task PortInUse_ReturnsWarningWithoutThrowing()
    {
        using var blocker = new TcpListener(IPAddress.Loopback, 0);
        blocker.Start();
        var occupiedPort = ((IPEndPoint)blocker.LocalEndpoint).Port;

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = occupiedPort },
            () => CreateSampleState());

        var result = await server.StartAsync();

        Assert.False(result.IsListening);
        Assert.Equal(0, result.BoundPort);
        Assert.NotNull(result.WarningMessage);
        Assert.Contains(occupiedPort.ToString(), result.WarningMessage, StringComparison.Ordinal);
        Assert.False(server.IsListening);
    }

    [Fact]
    public async Task GetStream_SendsInitialAndThrottledSseEvents()
    {
        var sequence = 1UL;
        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0, MaxSseHz = 20 },
            () => CreateSampleState() with
            {
                Frame = new TelemetryFrame
                {
                    ReceivedAtUtc = DateTimeOffset.UtcNow,
                    Sequence = Interlocked.Read(ref sequence)
                }
            });

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var response = await http.GetAsync("/api/stream", HttpCompletionOption.ResponseHeadersRead, cts.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        await using var stream = await response.Content.ReadAsStreamAsync(cts.Token);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        var firstEventLine = await reader.ReadLineAsync(cts.Token);
        var firstDataLine = await reader.ReadLineAsync(cts.Token);
        var firstBlankLine = await reader.ReadLineAsync(cts.Token);

        Assert.Equal("event: state", firstEventLine);
        Assert.NotNull(firstDataLine);
        Assert.StartsWith("data: ", firstDataLine, StringComparison.Ordinal);
        Assert.Equal(string.Empty, firstBlankLine);

        // Burst 25 updates within ~10ms; throttling at <= 20 Hz must coalesce them.
        for (var i = 0; i < 25; i++)
        {
            Interlocked.Increment(ref sequence);
            server.NotifyStateChanged();
        }

        var nextEventLine = await reader.ReadLineAsync(cts.Token);
        var nextDataLine = await reader.ReadLineAsync(cts.Token);
        var nextBlankLine = await reader.ReadLineAsync(cts.Token);

        Assert.Equal("event: state", nextEventLine);
        Assert.NotNull(nextDataLine);
        Assert.StartsWith("data: ", nextDataLine, StringComparison.Ordinal);
        Assert.Contains("\"sequence\":26", nextDataLine, StringComparison.Ordinal);
        Assert.Equal(string.Empty, nextBlankLine);
    }

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("0.0.0.0")]
    [InlineData("169.254.1.10")]
    [InlineData("172.32.0.1")]
    public void Constructor_RejectsNonPrivateLanBindAddress(string invalidAddress)
    {
        var ex = Assert.Throws<ArgumentException>(() => new LocalWebServer(
            new LocalWebServerOptions { LanEnabled = true, LanBindAddress = invalidAddress },
            () => CreateSampleState()));

        Assert.Contains("RFC 1918", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("10.0.0.42", true)]
    [InlineData("172.16.5.10", true)]
    [InlineData("192.168.1.50", true)]
    [InlineData("127.0.0.1", false)]
    [InlineData("8.8.8.8", false)]
    public void TryParsePrivateIpv4_ValidatesRfc1918Only(string address, bool expected)
    {
        var ok = LocalWebServer.TryParsePrivateIpv4(address, out _);
        Assert.Equal(expected, ok);
    }

    [Fact]
    public async Task SharedWebUiAssets_Return200_ContainDisclaimer_AndZeroExternalCdnLinks()
    {
        var wwwRoot = FindHostWwwRoot();
        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0, WwwRootPath = wwwRoot },
            () => CreateSampleState());

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);

        var paths = new[]
        {
            "/",
            "/index.html",
            "/styles.css",
            "/app.js",
            "/views/flight.js",
            "/views/onfoot.js"
        };

        foreach (var path in paths)
        {
            var resp = await http.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var content = await resp.Content.ReadAsStringAsync();
            Assert.False(string.IsNullOrWhiteSpace(content));
            Assert.DoesNotContain("http://", content, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https://", content, StringComparison.OrdinalIgnoreCase);

            if (path is "/" or "/index.html")
            {
                Assert.Contains("Not affiliated with or endorsed by Cloud Imperium Games", content, StringComparison.Ordinal);
                Assert.DoesNotContain("MOCK", content, StringComparison.Ordinal);
            }
        }
    }

    private static string FindHostWwwRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "C5CNet.Host", "wwwroot");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate src/C5CNet.Host/wwwroot from test base directory.");
    }
}
