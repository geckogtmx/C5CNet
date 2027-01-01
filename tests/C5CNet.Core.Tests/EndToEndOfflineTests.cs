using System.Net;
using System.Text.Json;
using C5CNet.Core.Actions;
using C5CNet.Core.Bridge;
using C5CNet.Core.Config;
using C5CNet.Core.Diagnostics;
using C5CNet.Core.Server;
using C5CNet.Core.Telemetry;
using Sc.Game.Telemetry.V1;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class EndToEndOfflineTests : IDisposable
{
    private readonly string _tempDir;

    public EndToEndOfflineTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"c5cnet-e2e-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task FullOfflineLoop_ConnectsMapsPreservesContractTriggersActionRedactsStateAndStopsOnAuthRotation()
    {
        const string initialSecret = "e2e-alpha-passphrase-2027";
        const string rotatedSecret = "e2e-rotated-passphrase-999";

        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = initialSecret;
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false },
            new TriggerableAction { ActionName = "v_ping", Category = "Vehicle", Holdable = true });

        var passphraseStore = new E2EPassphraseStore(initialSecret);
        var settingsStore = new SettingsStore(Path.Combine(_tempDir, "settings.json"));
        var diagnosticsBuffer = new DiagnosticsBuffer();
        var snapshotExporter = new SnapshotExporter(Path.Combine(_tempDir, "snapshots"));

        await using var client = new TelemetryClient(
            passphraseStore,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var actionService = new ActionService(client);

        var connectedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var authFailedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.StateChanged += (_, state) =>
        {
            if (state == ConnectionState.ConnectedLive)
            {
                connectedTcs.TrySetResult();
            }
            else if (state == ConnectionState.AuthFailed)
            {
                authFailedTcs.TrySetResult();
            }
        };

        await using var webServer = new LocalWebServer(
            new LocalWebServerOptions
            {
                Port = 0,
                WwwRootPath = FindHostWwwRoot()
            },
            () => new LocalServerStateDto(
                ConnectionState: client.State.ToString(),
                StatusDetail: client.LastError,
                Frame: client.LatestFrame,
                ServerTimeUtc: DateTimeOffset.UtcNow));

        var startResult = await webServer.StartAsync();
        Assert.True(startResult.IsListening);

        var bridge = new DesktopBridge(
            passphraseStore,
            settingsStore,
            client,
            actionService,
            diagnosticsBuffer,
            snapshotExporter,
            () => null,
            () => new LanStatusInfo(false, startResult.BoundPort, $"http://127.0.0.1:{startResult.BoundPort}/", null, null, null),
            (enabled, _) => Task.FromResult(new LanStatusInfo(enabled, startResult.BoundPort, $"http://127.0.0.1:{startResult.BoundPort}/", null, null, null)));

        // Enqueue Frame 1 (Flight + On-Foot + Contract revision 7 with Details)
        server.EnqueueFrame(new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 1, GameTimeUnixMs = 1_700_000_001_000 },
            Game = new GameFrame
            {
                State = GameState.InGame,
                Debug = new GameDebugInfo
                {
                    Fps = 62.5f,
                    FrameTimeMs = 16.0f,
                    Server = new ServerPerformance { Fps = 29.4f },
                    Network = new NetworkStats { PingMs = 28.0f, BitsPerSecondIn = 8000 }
                }
            },
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Anvil F7C Hornet",
                    ClassName = "ANVL_Hornet_F7C",
                    Type = VehicleType.Spaceship,
                    Flight = new VehicleFlight
                    {
                        Instruments = new VehicleFlightInstruments { Speed = 215f, Heading = 45f }
                    }
                }
            },
            Actor = new ActorFrame
            {
                Vitals = new ActorVitals { Health = new Gauge { Current = 98f, Max = 100f } },
                State = new ActorState
                {
                    PlayerName = $"Pilot-{initialSecret}",
                    Locomotion = ActorLocomotionState.Seated,
                    TrackedContract = new ActorContract
                    {
                        Revision = 7,
                        Details = new ContractDetails
                        {
                            Title = "ERT Bounty",
                            CurrentObjective = new ContractObjective { Text = "Eliminate Hammerhead" }
                        }
                    }
                }
            }
        });

        // Enqueue Frame 2 (same Contract revision 7, Details omitted -> must be preserved by TrackedContractCache)
        server.EnqueueFrame(new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 2, GameTimeUnixMs = 1_700_000_001_050 },
            Game = new GameFrame { State = GameState.InGame },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    PlayerName = "CmdrGecko",
                    TrackedContract = new ActorContract { Revision = 7 }
                }
            }
        });

        await client.StartAsync();
        await connectedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Pump the 2 frames from client.Frames into diagnosticsBuffer
        var receivedFrames = new List<TelemetryFrame>();
        using var readCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (receivedFrames.Count < 2)
        {
            var frame = await client.Frames.ReadAsync(readCts.Token);
            if (frame.Diagnostics is not null)
            {
                diagnosticsBuffer.Record(frame.Diagnostics);
            }
            receivedFrames.Add(frame);
        }

        Assert.Equal("Anvil F7C Hornet", receivedFrames[0].Flight!.ShipName);
        Assert.Equal("ERT Bounty", receivedFrames[1].Actor!.TrackedContractTitle);
        Assert.Equal("Eliminate Hammerhead", receivedFrames[1].Actor!.TrackedContractObjective);
        Assert.Equal(1, diagnosticsBuffer.Count);

        // List & trigger whitelisted action via DesktopBridge
        var refreshJson = await bridge.HandleMessageAsync("""{"id":"1","command":"refreshActions"}""");
        using (var refreshDoc = JsonDocument.Parse(refreshJson))
        {
            Assert.True(refreshDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal(2, refreshDoc.RootElement.GetProperty("data").GetProperty("actions").GetArrayLength());
        }

        var triggerJson = await bridge.HandleMessageAsync("""{"id":"2","command":"triggerAction","payload":{"actionId":"v_lights"}}""");
        using (var triggerDoc = JsonDocument.Parse(triggerJson))
        {
            Assert.True(triggerDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal("Ok", triggerDoc.RootElement.GetProperty("data").GetProperty("status").GetString());
        }
        Assert.Single(server.ReceivedTriggerRequests);

        // Verify LocalWebServer /api/state contains zero passphrase
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false })
        {
            BaseAddress = new Uri($"http://127.0.0.1:{startResult.BoundPort}")
        };
        var stateResp = await http.GetAsync("/api/state");
        Assert.Equal(HttpStatusCode.OK, stateResp.StatusCode);
        var stateBody = await stateResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain(initialSecret, stateBody, StringComparison.Ordinal);
        Assert.Contains("CmdrGecko", stateBody, StringComparison.Ordinal);

        // Export snapshot & verify redaction
        var exportJson = await bridge.HandleMessageAsync("""{"id":"3","command":"exportSnapshot"}""");
        Assert.DoesNotContain(initialSecret, exportJson, StringComparison.Ordinal);
        using var exportDoc = JsonDocument.Parse(exportJson);
        var snapshotPath = exportDoc.RootElement.GetProperty("data").GetProperty("filePath").GetString();
        Assert.NotNull(snapshotPath);
        Assert.True(File.Exists(snapshotPath));

        var snapshotContent = await File.ReadAllTextAsync(snapshotPath!);
        Assert.DoesNotContain(initialSecret, snapshotContent, StringComparison.Ordinal);
        using (JsonDocument.Parse(snapshotContent)) { }

        // Rotate passphrase -> AuthFailed stops retry loop & clears ActionService cache
        server.ExpectedPassphrase = rotatedSecret;
        var postRotateActions = await actionService.RefreshActionsAsync();
        Assert.Empty(postRotateActions);

        await authFailedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(ConnectionState.AuthFailed, client.State);
        Assert.Empty(actionService.CachedActions);

        await Task.Delay(100);
        var callsAtAuthFailed = server.StreamCallCount;
        await Task.Delay(300);
        Assert.Equal(callsAtAuthFailed, server.StreamCallCount);

        await client.StopAsync();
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

        throw new DirectoryNotFoundException("Could not locate src/C5CNet.Host/wwwroot.");
    }

    private sealed class E2EPassphraseStore : IPassphraseStore
    {
        private string? _secret;

        public E2EPassphraseStore(string? initial) => _secret = initial;
        public bool HasPassphrase => !string.IsNullOrWhiteSpace(_secret);
        public void Save(string passphrase) => _secret = passphrase.Trim();
        public string? Load() => _secret;
        public void Clear() => _secret = null;
    }
}
