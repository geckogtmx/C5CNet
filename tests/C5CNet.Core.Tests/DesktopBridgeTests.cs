using System.Text.Json;
using C5CNet.Core.Actions;
using C5CNet.Core.Bridge;
using C5CNet.Core.Config;
using C5CNet.Core.Diagnostics;
using C5CNet.Core.Telemetry;
using Sc.Game.Telemetry.V1;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class DesktopBridgeTests : IDisposable
{
    private readonly string _tempDir;

    public DesktopBridgeTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"c5cnet-bridge-tests-{Guid.NewGuid():N}");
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
    public async Task GetBootstrap_ReturnsStateAndLanInfo_WithoutEchoingPassphrase()
    {
        const string secret = "super-secret-passphrase-123";
        await using var ctx = await CreateContextAsync(initialPassphrase: secret);

        var responseJson = await ctx.Bridge.HandleMessageAsync("""{"id":"1","command":"getBootstrap"}""");

        Assert.DoesNotContain(secret, responseJson, StringComparison.Ordinal);

        using var doc = JsonDocument.Parse(responseJson);
        var root = doc.RootElement;
        Assert.True(root.GetProperty("ok").GetBoolean());
        Assert.Equal("1", root.GetProperty("id").GetString());
        Assert.Equal("getBootstrap", root.GetProperty("command").GetString());

        var data = root.GetProperty("data");
        Assert.True(data.GetProperty("hasPassphrase").GetBoolean());
        Assert.Equal("Disconnected", data.GetProperty("connectionState").GetString());
        Assert.False(data.GetProperty("lanEnabled").GetBoolean());
        Assert.Equal(8080, data.GetProperty("lanPort").GetInt32());
        Assert.Equal("http://127.0.0.1:8080/", data.GetProperty("localUrl").GetString());
    }

    [Fact]
    public async Task SavePassphrase_StoresSecret_AndNeverEchoesPassphrase()
    {
        const string secret = "alpha-bravo-charlie";
        await using var ctx = await CreateContextAsync();

        var requestJson = JsonSerializer.Serialize(new
        {
            id = "req-save",
            command = "savePassphrase",
            payload = new { passphrase = secret }
        });

        var responseJson = await ctx.Bridge.HandleMessageAsync(requestJson);

        Assert.DoesNotContain(secret, responseJson, StringComparison.Ordinal);
        Assert.Equal(secret, ctx.PassphraseStore.Load());

        using var doc = JsonDocument.Parse(responseJson);
        var root = doc.RootElement;
        Assert.True(root.GetProperty("ok").GetBoolean());
        Assert.True(root.GetProperty("data").GetProperty("hasPassphrase").GetBoolean());
    }

    [Fact]
    public async Task PastePassphraseFromClipboard_SavesClipboardText_AndRejectsEmptyClipboard()
    {
        const string clipboardSecret = "delta-echo-foxtrot";
        string? clipboardValue = clipboardSecret;
        await using var ctx = await CreateContextAsync(clipboardReader: () => clipboardValue);

        var okJson = await ctx.Bridge.HandleMessageAsync("""{"id":"p1","command":"pastePassphraseFromClipboard"}""");
        Assert.DoesNotContain(clipboardSecret, okJson, StringComparison.Ordinal);
        Assert.Equal(clipboardSecret, ctx.PassphraseStore.Load());

        using (var okDoc = JsonDocument.Parse(okJson))
        {
            Assert.True(okDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.True(okDoc.RootElement.GetProperty("data").GetProperty("hasPassphrase").GetBoolean());
        }

        clipboardValue = "   ";
        var emptyJson = await ctx.Bridge.HandleMessageAsync("""{"id":"p2","command":"pastePassphraseFromClipboard"}""");
        using var emptyDoc = JsonDocument.Parse(emptyJson);
        Assert.False(emptyDoc.RootElement.GetProperty("ok").GetBoolean());
        Assert.Equal("CLIPBOARD_EMPTY", emptyDoc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task ClearPassphrase_ClearsStoredSecret()
    {
        await using var ctx = await CreateContextAsync(initialPassphrase: "to-be-cleared");
        Assert.True(ctx.PassphraseStore.HasPassphrase);

        var responseJson = await ctx.Bridge.HandleMessageAsync("""{"id":"c1","command":"clearPassphrase"}""");

        Assert.False(ctx.PassphraseStore.HasPassphrase);
        using var doc = JsonDocument.Parse(responseJson);
        Assert.True(doc.RootElement.GetProperty("ok").GetBoolean());
        Assert.False(doc.RootElement.GetProperty("data").GetProperty("hasPassphrase").GetBoolean());
    }

    [Fact]
    public async Task RefreshActionsAndTriggerAction_HappyPath_AgainstFakeTelemetryServer()
    {
        const string secret = "bridge-action-secret";
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = secret;
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false },
            new TriggerableAction { ActionName = "v_ping", Category = "Vehicle", Holdable = true });

        await using var ctx = await CreateContextAsync(initialPassphrase: secret, serverPort: server.Port);

        var refreshJson = await ctx.Bridge.HandleMessageAsync("""{"id":"r1","command":"refreshActions"}""");
        using (var refreshDoc = JsonDocument.Parse(refreshJson))
        {
            Assert.True(refreshDoc.RootElement.GetProperty("ok").GetBoolean());
            var actions = refreshDoc.RootElement.GetProperty("data").GetProperty("actions");
            Assert.Equal(2, actions.GetArrayLength());
            Assert.Equal("v_lights", actions[0].GetProperty("actionName").GetString());
        }

        var triggerJson = await ctx.Bridge.HandleMessageAsync(
            """{"id":"t1","command":"triggerAction","payload":{"actionId":"v_ping","holdMs":250}}""");
        using (var triggerDoc = JsonDocument.Parse(triggerJson))
        {
            Assert.True(triggerDoc.RootElement.GetProperty("ok").GetBoolean());
            var data = triggerDoc.RootElement.GetProperty("data");
            Assert.Equal("Ok", data.GetProperty("status").GetString());
            Assert.True(data.GetProperty("succeeded").GetBoolean());
            Assert.Equal("v_ping", data.GetProperty("actionName").GetString());
        }

        Assert.Single(server.ReceivedTriggerRequests);
        Assert.Equal("v_ping", server.ReceivedTriggerRequests[0].ActionName);
        Assert.Equal(250u, server.ReceivedTriggerRequests[0].HoldMs);
    }

    [Fact]
    public async Task ExportSnapshot_WritesRedactedFile_AndReturnsPath()
    {
        const string secret = "snapshot-secret-do-not-leak";
        await using var ctx = await CreateContextAsync(initialPassphrase: secret);

        var responseJson = await ctx.Bridge.HandleMessageAsync("""{"id":"s1","command":"exportSnapshot"}""");
        Assert.DoesNotContain(secret, responseJson, StringComparison.Ordinal);

        using var doc = JsonDocument.Parse(responseJson);
        Assert.True(doc.RootElement.GetProperty("ok").GetBoolean());
        var filePath = doc.RootElement.GetProperty("data").GetProperty("filePath").GetString();
        Assert.False(string.IsNullOrWhiteSpace(filePath));
        Assert.True(File.Exists(filePath));

        var fileContent = await File.ReadAllTextAsync(filePath!);
        Assert.DoesNotContain(secret, fileContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SetLanEnabled_PersistsSetting_AndReturnsUpdatedLanStatus()
    {
        await using var ctx = await CreateContextAsync();

        var responseJson = await ctx.Bridge.HandleMessageAsync(
            """{"id":"l1","command":"setLanEnabled","payload":{"enabled":true}}""");

        using var doc = JsonDocument.Parse(responseJson);
        Assert.True(doc.RootElement.GetProperty("ok").GetBoolean());
        var data = doc.RootElement.GetProperty("data");
        Assert.True(data.GetProperty("lanEnabled").GetBoolean());
        Assert.Equal("http://192.168.1.50:8080/", data.GetProperty("lanUrl").GetString());
        Assert.Contains("<svg", data.GetProperty("lanQrSvg").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.True(ctx.SettingsStore.Load().LanEnabled);
    }

    [Theory]
    [InlineData(null, "MALFORMED_JSON")]
    [InlineData("", "MALFORMED_JSON")]
    [InlineData("{not-json", "MALFORMED_JSON")]
    [InlineData("[]", "MALFORMED_JSON")]
    [InlineData("""{"id":"x1"}""", "INVALID_REQUEST")]
    [InlineData("""{"id":"x2","command":"executeShell"}""", "UNKNOWN_COMMAND")]
    [InlineData("""{"id":"x3","command":"getPassphrase"}""", "UNKNOWN_COMMAND")]
    public async Task MalformedOrUnknownCommands_ReturnStructuredErrorWithoutThrowing(
        string? rawJson,
        string expectedErrorCode)
    {
        await using var ctx = await CreateContextAsync();

        var responseJson = await ctx.Bridge.HandleMessageAsync(rawJson);

        using var doc = JsonDocument.Parse(responseJson);
        var root = doc.RootElement;
        Assert.False(root.GetProperty("ok").GetBoolean());
        Assert.Equal(expectedErrorCode, root.GetProperty("error").GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("error").GetProperty("message").GetString()));
    }

    private async Task<BridgeTestContext> CreateContextAsync(
        string? initialPassphrase = null,
        int serverPort = 2942,
        Func<string?>? clipboardReader = null)
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        var snapshotsDir = Path.Combine(_tempDir, "snapshots");

        var passphraseStore = new TestPassphraseStore(initialPassphrase);
        var settingsStore = new SettingsStore(settingsPath);
        var telemetryClient = new TelemetryClient(
            passphraseStore,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = serverPort });
        var actionService = new ActionService(telemetryClient);
        var diagnosticsBuffer = new DiagnosticsBuffer();
        var snapshotExporter = new SnapshotExporter(snapshotsDir);

        var lanEnabled = false;
        LanStatusInfo GetStatus() => new(
            LanEnabled: lanEnabled,
            LanPort: 8080,
            LocalUrl: "http://127.0.0.1:8080/",
            LanUrl: lanEnabled ? "http://192.168.1.50:8080/" : null,
            LanQrSvg: lanEnabled ? "<svg>mock-qr</svg>" : null,
            ServerWarning: null);

        Task<LanStatusInfo> SetLanAsync(bool enabled, CancellationToken _)
        {
            lanEnabled = enabled;
            return Task.FromResult(GetStatus());
        }

        var bridge = new DesktopBridge(
            passphraseStore,
            settingsStore,
            telemetryClient,
            actionService,
            diagnosticsBuffer,
            snapshotExporter,
            clipboardReader ?? (() => null),
            GetStatus,
            SetLanAsync);

        await Task.CompletedTask;
        return new BridgeTestContext(passphraseStore, settingsStore, telemetryClient, actionService, bridge);
    }

    private sealed class TestPassphraseStore : IPassphraseStore
    {
        private string? _passphrase;

        public TestPassphraseStore(string? initial = null)
        {
            _passphrase = initial;
        }

        public bool HasPassphrase => !string.IsNullOrWhiteSpace(_passphrase);

        public void Save(string passphrase)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(passphrase);
            _passphrase = passphrase.Trim();
        }

        public string? Load() => _passphrase;

        public void Clear() => _passphrase = null;
    }

    private sealed class BridgeTestContext : IAsyncDisposable
    {
        public BridgeTestContext(
            TestPassphraseStore passphraseStore,
            SettingsStore settingsStore,
            TelemetryClient telemetryClient,
            ActionService actionService,
            DesktopBridge bridge)
        {
            PassphraseStore = passphraseStore;
            SettingsStore = settingsStore;
            TelemetryClient = telemetryClient;
            ActionService = actionService;
            Bridge = bridge;
        }

        public TestPassphraseStore PassphraseStore { get; }
        public SettingsStore SettingsStore { get; }
        public TelemetryClient TelemetryClient { get; }
        public ActionService ActionService { get; }
        public DesktopBridge Bridge { get; }

        public async ValueTask DisposeAsync()
        {
            ActionService.Dispose();
            await TelemetryClient.DisposeAsync();
        }
    }
}
