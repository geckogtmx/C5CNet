using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using C5CNet.Core.Actions;
using C5CNet.Core.Catalog;
using C5CNet.Core.Config;
using C5CNet.Core.Layout;
using C5CNet.Core.Server;
using C5CNet.Core.Telemetry;
using Sc.Game.Telemetry.V1;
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
    public async Task LocalWebServer_ServesWidgetsJsWith200()
    {
        var wwwRoot = FindHostWwwRoot();
        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0, WwwRootPath = wwwRoot },
            () => CreateSampleState());

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);
        using var resp = await http.GetAsync("/widgets.js");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("createNumberCard", body, StringComparison.Ordinal);
        Assert.Contains("createBarGauge", body, StringComparison.Ordinal);
        Assert.Contains("createStatusBadge", body, StringComparison.Ordinal);
        Assert.Contains("createAnnunciatorPill", body, StringComparison.Ordinal);
        Assert.Contains("createActionButton", body, StringComparison.Ordinal);
        Assert.Contains("SLOW_PATCH_INTERVAL_MS", body, StringComparison.Ordinal);
    }

    [Fact]
    public void FrontendAssets_ContainZeroExternalCdnLinksAndIncludeDisclaimer()
    {
        var wwwRoot = FindHostWwwRoot();
        var assetFiles = Directory.GetFiles(wwwRoot, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".html", StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".js", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.Contains(assetFiles, f => Path.GetFileName(f).Equals("widgets.js", StringComparison.OrdinalIgnoreCase));

        foreach (var file in assetFiles)
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("http://", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https://", text, StringComparison.OrdinalIgnoreCase);
        }

        var indexHtml = File.ReadAllText(Path.Combine(wwwRoot, "index.html"));
        Assert.Contains("Unofficial", indexHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Cloud Imperium Games", indexHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Passphrase rejected by Star Citizen", indexHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LocalWebServer_UnavailableLanIp_FallsBackToLoopbackWithWarning()
    {
        await using var server = new LocalWebServer(
            new LocalWebServerOptions
            {
                Port = 0,
                LanEnabled = true,
                LanBindAddress = "10.254.253.252"
            },
            () => CreateSampleState());

        var start = await server.StartAsync();
        Assert.True(start.IsListening);
        Assert.True(start.BoundPort > 0);
        Assert.NotNull(start.WarningMessage);
        Assert.Contains("loopback only", start.WarningMessage, StringComparison.OrdinalIgnoreCase);

        using var http = CreateClient(start.BoundPort);
        using var resp = await http.GetAsync("/api/state");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task LocalWebServer_RaisesOnPairingChanged_WhenLanClientPairs()
    {
        var pairing = new LanPairingService();
        var observedCount = -1;

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(),
            pairingService: pairing);
        server.OnPairingChanged += count => observedCount = count;

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);
        using var resp = await http.PostAsync(
            "/api/pair",
            new StringContent(JsonSerializer.Serialize(new { pin = pairing.CurrentPin }), System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(1, observedCount);
    }

    [Fact]
    public async Task LocalWebServer_ServesStreamDeckJsWith200()
    {
        var wwwRoot = FindHostWwwRoot();
        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0, WwwRootPath = wwwRoot },
            () => CreateSampleState());

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);
        using var resp = await http.GetAsync("/views/streamdeck.js");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("renderStreamDeckPanel", body, StringComparison.Ordinal);
        Assert.Contains("/api/actions/", body, StringComparison.Ordinal);
        Assert.Contains("/api/field/", body, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", body, StringComparison.OrdinalIgnoreCase);

        var indexHtml = File.ReadAllText(Path.Combine(wwwRoot, "index.html"));
        Assert.Contains("lan-pin-modal", indexHtml, StringComparison.Ordinal);
        Assert.Contains("Unlock Cockpit Buttons (Enter PIN)", indexHtml, StringComparison.Ordinal);

        var appJs = File.ReadAllText(Path.Combine(wwwRoot, "app.js"));
        Assert.Contains("LAN PAIRED (ACTION READY)", appJs, StringComparison.Ordinal);
        Assert.Contains("/api/pair", appJs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LocalWebServer_ServesLayoutEditorJsWith200_AndIndexSupportsPopout()
    {
        var wwwRoot = FindHostWwwRoot();
        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0, WwwRootPath = wwwRoot },
            () => CreateSampleState());

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);

        using var editorResp = await http.GetAsync("/views/layout-editor.js");
        Assert.Equal(HttpStatusCode.OK, editorResp.StatusCode);
        var editorBody = await editorResp.Content.ReadAsStringAsync();
        Assert.Contains("applySnapGridLayout", editorBody, StringComparison.Ordinal);
        Assert.Contains("renderPresetToolbar", editorBody, StringComparison.Ordinal);

        using var popoutResp = await http.GetAsync("/?tab=systems&popout=1");
        Assert.Equal(HttpStatusCode.OK, popoutResp.StatusCode);

        var appJs = File.ReadAllText(Path.Combine(wwwRoot, "app.js"));
        Assert.Contains("popout=1", appJs, StringComparison.Ordinal);
        Assert.Contains("uiPage", appJs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LocalWebServer_ServesSystemsAndTurretViewsWith200()
    {
        var wwwRoot = FindHostWwwRoot();
        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0, WwwRootPath = wwwRoot },
            () => CreateSampleState());

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);

        foreach (var path in new[] { "/views/flight.js", "/views/turret.js", "/views/mining.js", "/views/salvage.js", "/views/onfoot.js" })
        {
            using var resp = await http.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var body = await resp.Content.ReadAsStringAsync();
            Assert.DoesNotContain("http://", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https://", body, StringComparison.OrdinalIgnoreCase);
        }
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
            "/widgets.js",
            "/views/flight.js",
            "/views/mining.js",
            "/views/salvage.js",
            "/views/turret.js",
            "/views/onfoot.js",
            "/views/layout-editor.js",
            "/views/streamdeck.js"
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

    [Fact]
    public async Task LoopbackTrigger_SucceedsAsStreamDeckPress()
    {
        await using var fakeTelemetry = await FakeTelemetryServer.StartAsync();
        fakeTelemetry.ExpectedPassphrase = "streamdeck-secret";
        fakeTelemetry.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false },
            new TriggerableAction { ActionName = "v_ping", Category = "Vehicle", Holdable = true });

        var passphraseStore = new TestPassphraseStore("streamdeck-secret");
        await using var telemetryClient = new TelemetryClient(
            passphraseStore,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = fakeTelemetry.Port });
        using var actionService = new ActionService(telemetryClient);
        await actionService.RefreshActionsAsync();

        var pairingService = new LanPairingService();

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(),
            actionService: actionService,
            pairingService: pairingService);

        var start = await server.StartAsync();
        Assert.True(start.IsListening);

        using var http = CreateClient(start.BoundPort);

        var tapResp = await http.PostAsync("/api/actions/v_lights/trigger", content: null);
        var tapJson = await tapResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, tapResp.StatusCode);
        using (var doc = JsonDocument.Parse(tapJson))
        {
            Assert.True(doc.RootElement.GetProperty("succeeded").GetBoolean());
            Assert.Equal("Ok", doc.RootElement.GetProperty("status").GetString());
            Assert.Equal("v_lights", doc.RootElement.GetProperty("actionName").GetString());
        }

        var holdResp = await http.PostAsync(
            "/api/actions/v_ping/trigger",
            new StringContent("{\"holdMs\":25000}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, holdResp.StatusCode);

        Assert.Equal(2, fakeTelemetry.TriggerActionCallCount);
        var requests = fakeTelemetry.ReceivedTriggerRequests;
        Assert.Equal("v_lights", requests[0].ActionName);
        Assert.False(requests[0].HasHoldMs);
        Assert.Equal("v_ping", requests[1].ActionName);
        Assert.True(requests[1].HasHoldMs);
        Assert.Equal(ActionService.MaxHoldMs, requests[1].HoldMs);
    }

    [Fact]
    public async Task HoldableAndInvalidTriggers_MapStatusCodesCleanly()
    {
        await using var fakeTelemetry = await FakeTelemetryServer.StartAsync();
        fakeTelemetry.ExpectedPassphrase = "hold-secret";
        fakeTelemetry.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });

        var passphraseStore = new TestPassphraseStore("hold-secret");
        await using var telemetryClient = new TelemetryClient(
            passphraseStore,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = fakeTelemetry.Port });
        using var actionService = new ActionService(telemetryClient);
        await actionService.RefreshActionsAsync();

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(),
            actionService: actionService);

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);

        var holdNotAllowed = await http.PostAsync(
            "/api/actions/v_lights/trigger",
            new StringContent("{\"holdMs\":500}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, holdNotAllowed.StatusCode);
        Assert.Contains("HoldNotAllowed", await holdNotAllowed.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var unknownAction = await http.PostAsync("/api/actions/v_unknown_action/trigger", content: null);
        Assert.Equal(HttpStatusCode.NotFound, unknownAction.StatusCode);
        Assert.Contains("UnknownAction", await unknownAction.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var badJson = await http.PostAsync(
            "/api/actions/v_lights/trigger",
            new StringContent("{not-json", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, badJson.StatusCode);
        Assert.Equal(0, fakeTelemetry.TriggerActionCallCount);
    }

    [Fact]
    public async Task UnpairedLanTrigger_Returns401()
    {
        await using var fakeTelemetry = await FakeTelemetryServer.StartAsync();
        fakeTelemetry.ExpectedPassphrase = "lan-unpaired-secret";
        fakeTelemetry.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });

        var passphraseStore = new TestPassphraseStore("lan-unpaired-secret");
        await using var telemetryClient = new TelemetryClient(
            passphraseStore,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = fakeTelemetry.Port });
        using var actionService = new ActionService(telemetryClient);
        await actionService.RefreshActionsAsync();

        var pairingService = new LanPairingService();

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(),
            actionService: actionService,
            pairingService: pairingService)
        {
            RemoteIpResolver = _ => IPAddress.Parse("192.168.1.42")
        };

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);

        var noAuthResp = await http.PostAsync("/api/actions/v_lights/trigger", content: null);
        Assert.Equal(HttpStatusCode.Unauthorized, noAuthResp.StatusCode);
        Assert.Contains("Pairing required", await noAuthResp.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        using var badTokenReq = new HttpRequestMessage(HttpMethod.Post, "/api/actions/v_lights/trigger");
        badTokenReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-valid-token");
        var badTokenResp = await http.SendAsync(badTokenReq);
        Assert.Equal(HttpStatusCode.Unauthorized, badTokenResp.StatusCode);
        Assert.Equal(0, fakeTelemetry.TriggerActionCallCount);
    }

    [Fact]
    public async Task PairedLanTrigger_SucceedsAsPairedLanTap()
    {
        await using var fakeTelemetry = await FakeTelemetryServer.StartAsync();
        fakeTelemetry.ExpectedPassphrase = "lan-paired-secret";
        fakeTelemetry.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });

        var passphraseStore = new TestPassphraseStore("lan-paired-secret");
        await using var telemetryClient = new TelemetryClient(
            passphraseStore,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = fakeTelemetry.Port });
        using var actionService = new ActionService(telemetryClient);
        await actionService.RefreshActionsAsync();

        var pairingService = new LanPairingService();

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(),
            actionService: actionService,
            pairingService: pairingService)
        {
            RemoteIpResolver = _ => IPAddress.Parse("192.168.1.50")
        };

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);

        var pairResp = await http.PostAsync(
            "/api/pair",
            new StringContent($"{{\"pin\":\"{pairingService.CurrentPin}\"}}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, pairResp.StatusCode);

        string token;
        using (var doc = JsonDocument.Parse(await pairResp.Content.ReadAsStringAsync()))
        {
            token = doc.RootElement.GetProperty("token").GetString()!;
        }
        Assert.False(string.IsNullOrWhiteSpace(token));

        using var triggerReq = new HttpRequestMessage(HttpMethod.Post, "/api/actions/v_lights/trigger");
        triggerReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var triggerResp = await http.SendAsync(triggerReq);

        Assert.Equal(HttpStatusCode.OK, triggerResp.StatusCode);
        Assert.Equal(1, fakeTelemetry.TriggerActionCallCount);

        pairingService.RevokeAll();

        using var revokedReq = new HttpRequestMessage(HttpMethod.Post, "/api/actions/v_lights/trigger");
        revokedReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var revokedResp = await http.SendAsync(revokedReq);
        Assert.Equal(HttpStatusCode.Unauthorized, revokedResp.StatusCode);
        Assert.Equal(1, fakeTelemetry.TriggerActionCallCount);
    }

    [Fact]
    public async Task WrongPin_Returns401_And_LocksOutAfterFiveFailures()
    {
        var pairingService = new LanPairingService();
        var wrongPin = pairingService.CurrentPin == "000000" ? "111111" : "000000";

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(),
            pairingService: pairingService)
        {
            RemoteIpResolver = _ => IPAddress.Parse("192.168.1.88")
        };

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);

        for (var attempt = 1; attempt < LanPairingService.MaxClientFailedAttempts; attempt++)
        {
            var resp = await http.PostAsync(
                "/api/pair",
                new StringContent($"{{\"pin\":\"{wrongPin}\"}}", Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        }

        var fifthResp = await http.PostAsync(
            "/api/pair",
            new StringContent($"{{\"pin\":\"{wrongPin}\"}}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.TooManyRequests, fifthResp.StatusCode);
        Assert.True(fifthResp.Headers.TryGetValues("Retry-After", out _));

        // Even the real PIN must be rejected during lockout cooldown.
        var lockedOutRealResp = await http.PostAsync(
            "/api/pair",
            new StringContent($"{{\"pin\":\"{pairingService.CurrentPin}\"}}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.TooManyRequests, lockedOutRealResp.StatusCode);
    }

    [Fact]
    public async Task FieldEndpoint_ReturnsFormattedValue_And_404OnUnknown()
    {
        var frame = new TelemetryFrame
        {
            ReceivedAtUtc = DateTimeOffset.UtcNow,
            Sequence = 77,
            Flight = new FlightDto(
                ShipName: "F7C Hornet",
                ClassName: "ANVL_Hornet_F7C",
                Manufacturer: "ANVL",
                VehicleType: "Spaceship",
                LightsEnabled: true,
                HullHealth: 0.92f,
                ShieldLevel: 0.85f,
                ShieldFaces: [0.9f, 0.8f, 0.85f, 0.85f],
                MasterMode: "Scm",
                MasterModeSpooled: true,
                DoorOpenState: "Closed",
                DoorLockState: "Locked",
                IsLanded: false,
                GearState: "Retracted",
                VtolState: null,
                AltitudeM: 1200,
                RadarAltitudeM: 350,
                VerticalSpeedMps: 0,
                SpeedMps: 100f,
                HeadingDeg: 90f,
                HydrogenFuel: 0.8f,
                QuantumFuel: 0.7f,
                BoostReserves: 0.95f,
                BoostEngaged: false,
                BoostCritical: false,
                GMeter: null,
                Coupled: new AvailabilityDto(true, true),
                Esp: null,
                GSafe: null,
                CruiseMode: null,
                SpeedLimiter: null,
                Power: null,
                QuantumState: null,
                QuantumSpoolRatio: null,
                QuantumCalibrationRatio: null,
                QuantumDestination: null,
                QuantumEtaSeconds: null,
                QuantumRemainingDistanceM: null)
        };

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => new LocalServerStateDto(
                nameof(ConnectionState.ConnectedLive),
                "Streaming",
                frame,
                DateTimeOffset.UtcNow));

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);

        var speedResp = await http.GetAsync("/api/field/speed");
        var speedJson = await speedResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, speedResp.StatusCode);
        using (var doc = JsonDocument.Parse(speedJson))
        {
            Assert.Equal("speed", doc.RootElement.GetProperty("fieldId").GetString());
            Assert.True(doc.RootElement.GetProperty("isAvailable").GetBoolean());
            Assert.Equal("360.0 km/h", doc.RootElement.GetProperty("displayText").GetString());
            Assert.Equal("360.0", doc.RootElement.GetProperty("formattedValue").GetString());
            Assert.Equal("km/h", doc.RootElement.GetProperty("unit").GetString());
        }

        var missingResp = await http.GetAsync("/api/field/nonexistent_field_xyz");
        Assert.Equal(HttpStatusCode.NotFound, missingResp.StatusCode);
    }

    [Fact]
    public async Task GetActions_ReturnsDiscoveredActionsAndFieldCatalog()
    {
        await using var fakeTelemetry = await FakeTelemetryServer.StartAsync();
        fakeTelemetry.ExpectedPassphrase = "catalog-secret";
        fakeTelemetry.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false },
            new TriggerableAction { ActionName = "v_ping", Category = "Vehicle", Holdable = true });

        var passphraseStore = new TestPassphraseStore("catalog-secret");
        await using var telemetryClient = new TelemetryClient(
            passphraseStore,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = fakeTelemetry.Port });
        using var actionService = new ActionService(telemetryClient);
        await actionService.RefreshActionsAsync();

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(),
            actionService: actionService);

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);

        var resp = await http.GetAsync("/api/actions");
        var json = await resp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(2, doc.RootElement.GetProperty("actions").GetArrayLength());
        Assert.True(doc.RootElement.GetProperty("fields").GetArrayLength() > 10);
        Assert.Contains("\"v_lights\"", json, StringComparison.Ordinal);
        Assert.Contains("\"lights\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostUiPage_RequiresAuthOnLan_And_InvokesCallback()
    {
        var pairingService = new LanPairingService();
        var received = new List<UiPageRequest>();
        var isLanClient = false;

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(),
            pairingService: pairingService,
            onUiPageRequested: req => received.Add(req))
        {
            RemoteIpResolver = _ => isLanClient ? IPAddress.Parse("192.168.1.99") : IPAddress.Loopback
        };

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);

        // Loopback succeeds without pairing token.
        var loopbackResp = await http.PostAsync(
            "/api/ui/page",
            new StringContent("{\"tab\":\"systems\",\"presetId\":\"combat\"}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, loopbackResp.StatusCode);
        Assert.Single(received);
        Assert.Equal(new UiPageRequest("systems", "combat"), received[0]);

        // Unpaired LAN is rejected with 401.
        isLanClient = true;
        var lanUnpairedResp = await http.PostAsync(
            "/api/ui/page",
            new StringContent("{\"tab\":\"flight\"}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, lanUnpairedResp.StatusCode);
        Assert.Single(received);

        // Paired LAN succeeds.
        Assert.True(pairingService.TryPair(pairingService.CurrentPin, "192.168.1.99", out var token));
        using var pairedReq = new HttpRequestMessage(HttpMethod.Post, "/api/ui/page");
        pairedReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        pairedReq.Content = new StringContent("{\"presetId\":\"mining\"}", Encoding.UTF8, "application/json");
        var lanPairedResp = await http.SendAsync(pairedReq);
        Assert.Equal(HttpStatusCode.OK, lanPairedResp.StatusCode);
        Assert.Equal(2, received.Count);
        Assert.Equal(new UiPageRequest(null, "mining"), received[1]);

        // Empty payload returns 400.
        var emptyResp = await http.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/ui/page")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        });
        Assert.Equal(HttpStatusCode.BadRequest, emptyResp.StatusCode);
    }

    [Fact]
    public async Task StateAndStream_NeverExposePinOrPassphrase()
    {
        const string sentinelPassphrase = "TOP-SECRET-SC-PASSPHRASE";
        var pairingService = new LanPairingService();
        var pin = pairingService.CurrentPin;
        Assert.True(pairingService.TryPair(pin, "192.168.1.77", out var pairedToken));

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(playerName: $"Pilot-{sentinelPassphrase}"),
            sanitizer: json => json.Replace(sentinelPassphrase, "[REDACTED]", StringComparison.Ordinal),
            pairingService: pairingService);

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);

        var stateJson = await (await http.GetAsync("/api/state")).Content.ReadAsStringAsync();
        Assert.DoesNotContain(sentinelPassphrase, stateJson, StringComparison.Ordinal);
        Assert.DoesNotContain(pin, stateJson, StringComparison.Ordinal);
        Assert.DoesNotContain(pairedToken!, stateJson, StringComparison.Ordinal);
        Assert.DoesNotContain("pairingPin", stateJson, StringComparison.OrdinalIgnoreCase);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var streamResp = await http.GetAsync("/api/stream", HttpCompletionOption.ResponseHeadersRead, cts.Token);
        await using var stream = await streamResp.Content.ReadAsStreamAsync(cts.Token);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        _ = await reader.ReadLineAsync(cts.Token);
        var dataLine = await reader.ReadLineAsync(cts.Token);

        Assert.NotNull(dataLine);
        Assert.DoesNotContain(sentinelPassphrase, dataLine, StringComparison.Ordinal);
        Assert.DoesNotContain(pin, dataLine, StringComparison.Ordinal);
        Assert.DoesNotContain(pairedToken!, dataLine, StringComparison.Ordinal);

        // Ensure PIN management routes are never mounted on HTTP.
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/pairing/pin")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await http.PostAsync("/api/pairing/rotate", null)).StatusCode);
    }

    [Fact]
    public async Task ErrorResponses_AreSanitized()
    {
        const string sentinelSecret = "RAW-SECRET-IN-ERROR";
        await using var fakeTelemetry = await FakeTelemetryServer.StartAsync();
        fakeTelemetry.ExpectedPassphrase = "ok-passphrase";
        fakeTelemetry.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });
        fakeTelemetry.TriggerHandler = _ => new TriggerGameActionResponse
        {
            Status = TriggerGameActionStatus.Failed,
            Message = $"Game error containing {sentinelSecret}"
        };

        var passphraseStore = new TestPassphraseStore("ok-passphrase");
        await using var telemetryClient = new TelemetryClient(
            passphraseStore,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = fakeTelemetry.Port });
        using var actionService = new ActionService(telemetryClient);
        await actionService.RefreshActionsAsync();

        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0 },
            () => CreateSampleState(),
            sanitizer: json => json.Replace(sentinelSecret, "[REDACTED]", StringComparison.Ordinal),
            actionService: actionService);

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);

        var resp = await http.PostAsync("/api/actions/v_lights/trigger", content: null);
        var body = await resp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadGateway, resp.StatusCode);
        Assert.DoesNotContain(sentinelSecret, body, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PortInUse_WithEphemeralFallback_BindsLoopbackAndReturnsWarning()
    {
        using var blocker = new TcpListener(IPAddress.Loopback, 0);
        blocker.Start();
        var occupiedPort = ((IPEndPoint)blocker.LocalEndpoint).Port;

        await using var server = new LocalWebServer(
            new LocalWebServerOptions
            {
                Port = occupiedPort,
                FallbackToEphemeralLoopbackOnPortCollision = true
            },
            () => CreateSampleState());

        var result = await server.StartAsync();

        Assert.True(result.IsListening);
        Assert.True(result.BoundPort > 0);
        Assert.NotEqual(occupiedPort, result.BoundPort);
        Assert.NotNull(result.WarningMessage);
        Assert.Contains(occupiedPort.ToString(), result.WarningMessage, StringComparison.Ordinal);

        using var http = CreateClient(result.BoundPort);
        var resp = await http.GetAsync("/api/state");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task GetPresets_ReturnsSuggestedAndUserPresetsReadOnly()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"c5cnet-srv-presets-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var presetStore = new PresetStore(Path.Combine(tempDir, "presets.json"));
            presetStore.SaveUserPreset(new LayoutPreset(
                Id: "user-lan-slot",
                Name: "LAN Pilot Custom",
                RoleKey: RoleModeDetector.Flight,
                Tab: "flight",
                Widgets: [new LayoutWidgetPlacement("flight-attitude-bar", true, WidgetSize.L, 0)],
                IsSuggested: false,
                SourceSuggestedId: SuggestedPresets.FlightId));

            await using var server = new LocalWebServer(
                new LocalWebServerOptions { Port = 0 },
                () => CreateSampleState(),
                presetStore: presetStore,
                settingsProvider: () => new AppSettings { ActivePresetId = "user-lan-slot", AutoRoleSwitchEnabled = true });

            var start = await server.StartAsync();
            using var http = CreateClient(start.BoundPort);

            var resp = await http.GetAsync("/api/presets");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.Equal(5, doc.RootElement.GetProperty("suggestedPresets").GetArrayLength());
            Assert.Equal(1, doc.RootElement.GetProperty("userPresets").GetArrayLength());
            Assert.Equal("user-lan-slot", doc.RootElement.GetProperty("activePresetId").GetString());

            var postResp = await http.PostAsync("/api/presets", new StringContent("{}", Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.MethodNotAllowed, postResp.StatusCode);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task IndexHtml_HasFiveTabsAndSettingsDrawerIsNotDesktopOnly()
    {
        await using var server = new LocalWebServer(
            new LocalWebServerOptions { Port = 0, WwwRootPath = FindHostWwwRoot() },
            () => CreateSampleState());

        var start = await server.StartAsync();
        using var http = CreateClient(start.BoundPort);
        var html = await http.GetStringAsync("/");

        foreach (var tabId in new[] { "tab-flight", "tab-turret", "tab-mining", "tab-salvage", "tab-onfoot" })
        {
            Assert.Contains(tabId, html, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("tab-systems", html, StringComparison.Ordinal);
        Assert.Contains("id=\"desktop-drawer\" class=\"drawer hidden\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Settings &amp; LAN", html, StringComparison.Ordinal);
    }

    private sealed class TestPassphraseStore(string passphrase) : IPassphraseStore
    {
        private string? _passphrase = passphrase;
        public bool HasPassphrase => !string.IsNullOrWhiteSpace(_passphrase);
        public void Save(string passphraseToSave) => _passphrase = passphraseToSave;
        public string? Load() => _passphrase;
        public void Clear() => _passphrase = null;
    }
}
