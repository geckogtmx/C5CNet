using System.Text.Json;
using C5CNet.Core.Actions;
using C5CNet.Core.Bridge;
using C5CNet.Core.Catalog;
using C5CNet.Core.Config;
using C5CNet.Core.Diagnostics;
using C5CNet.Core.Layout;
using C5CNet.Core.Server;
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

    [Fact]
    public async Task GetBootstrap_IncludesPresetsCatalogAndPin()
    {
        const string secret = "bootstrap-secret-never-echo";
        await using var ctx = await CreateContextAsync(initialPassphrase: secret);

        var responseJson = await ctx.Bridge.HandleMessageAsync("""{"id":"b1","command":"getBootstrap"}""");
        Assert.DoesNotContain(secret, responseJson, StringComparison.Ordinal);

        using var doc = JsonDocument.Parse(responseJson);
        var data = doc.RootElement.GetProperty("data");

        Assert.Equal(8, data.GetProperty("suggestedPresets").GetArrayLength());
        Assert.Equal(0, data.GetProperty("userPresets").GetArrayLength());
        Assert.True(data.GetProperty("autoRoleSwitchEnabled").GetBoolean());
        Assert.Equal(RoleModeDetector.FlightPilot, data.GetProperty("detectedRole").GetString());
        Assert.Equal(ctx.PairingService.CurrentPin, data.GetProperty("pairingPin").GetString());
        Assert.Equal(0, data.GetProperty("pairedClientCount").GetInt32());
        Assert.True(data.GetProperty("fieldCatalog").GetArrayLength() > 10);
    }

    [Fact]
    public async Task SaveExportImportResetPreset_CommandsRoundTrip()
    {
        await using var ctx = await CreateContextAsync();

        var saveReq = JsonSerializer.Serialize(new
        {
            id = "pr-save",
            command = "saveUserPreset",
            payload = new
            {
                activate = true,
                preset = new
                {
                    id = "custom-combat",
                    name = "Custom Combat",
                    roleKey = RoleModeDetector.CombatSecurityEscort,
                    tab = "systems",
                    widgets = new[]
                    {
                        new { widgetId = "systems-shields-arcs", visible = true, size = "L", order = 0 },
                        new { widgetId = "systems-countermeasures", visible = true, size = "M", order = 1 }
                    }
                }
            }
        });

        var saveJson = await ctx.Bridge.HandleMessageAsync(saveReq);
        using (var saveDoc = JsonDocument.Parse(saveJson))
        {
            Assert.True(saveDoc.RootElement.GetProperty("ok").GetBoolean());
            var data = saveDoc.RootElement.GetProperty("data");
            Assert.Equal("custom-combat", data.GetProperty("preset").GetProperty("id").GetString());
            Assert.Equal("custom-combat", data.GetProperty("activePresetId").GetString());
            Assert.Single(data.GetProperty("userPresets").EnumerateArray());
        }

        var getPresetsJson = await ctx.Bridge.HandleMessageAsync("""{"id":"pr-get","command":"getPresets"}""");
        using (var getDoc = JsonDocument.Parse(getPresetsJson))
        {
            Assert.True(getDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Single(getDoc.RootElement.GetProperty("data").GetProperty("userPresets").EnumerateArray());
        }

        var exportJson = await ctx.Bridge.HandleMessageAsync("""{"id":"pr-exp","command":"exportPresetJson","payload":{"id":"custom-combat"}}""");
        string exportedPayload;
        using (var expDoc = JsonDocument.Parse(exportJson))
        {
            Assert.True(expDoc.RootElement.GetProperty("ok").GetBoolean());
            exportedPayload = expDoc.RootElement.GetProperty("data").GetProperty("json").GetString()!;
        }
        Assert.Contains("custom-combat", exportedPayload, StringComparison.Ordinal);

        var deleteJson = await ctx.Bridge.HandleMessageAsync("""{"id":"pr-del","command":"deleteUserPreset","payload":{"id":"custom-combat"}}""");
        using (var delDoc = JsonDocument.Parse(deleteJson))
        {
            Assert.True(delDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.True(delDoc.RootElement.GetProperty("data").GetProperty("deleted").GetBoolean());
            Assert.Equal(0, delDoc.RootElement.GetProperty("data").GetProperty("userPresets").GetArrayLength());
            Assert.Null(ctx.SettingsStore.Load().ActivePresetId);
        }

        var importReq = JsonSerializer.Serialize(new
        {
            id = "pr-imp",
            command = "importPresetJson",
            payload = new { json = exportedPayload, activate = true }
        });
        var importJson = await ctx.Bridge.HandleMessageAsync(importReq);
        using (var impDoc = JsonDocument.Parse(importJson))
        {
            Assert.True(impDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal("custom-combat", impDoc.RootElement.GetProperty("data").GetProperty("preset").GetProperty("id").GetString());
            Assert.Equal("custom-combat", ctx.SettingsStore.Load().ActivePresetId);
        }

        var resetJson = await ctx.Bridge.HandleMessageAsync(
            JsonSerializer.Serialize(new
            {
                id = "pr-rst",
                command = "resetToSuggestedPreset",
                payload = new { id = SuggestedPresets.FlightPilotId }
            }));
        using (var rstDoc = JsonDocument.Parse(resetJson))
        {
            Assert.True(rstDoc.RootElement.GetProperty("ok").GetBoolean());
            var preset = rstDoc.RootElement.GetProperty("data").GetProperty("preset");
            Assert.Equal(SuggestedPresets.FlightPilotId, preset.GetProperty("id").GetString());
            Assert.True(preset.GetProperty("isSuggested").GetBoolean());
        }

        var setActiveJson = await ctx.Bridge.HandleMessageAsync(
            JsonSerializer.Serialize(new
            {
                id = "pr-act",
                command = "setActivePreset",
                payload = new { presetId = SuggestedPresets.MiningId }
            }));
        using (var actDoc = JsonDocument.Parse(setActiveJson))
        {
            Assert.True(actDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal(SuggestedPresets.MiningId, ctx.SettingsStore.Load().ActivePresetId);
        }
    }

    [Fact]
    public async Task RotatePinAndRevokeDevices_UpdatePairingState()
    {
        await using var ctx = await CreateContextAsync();
        var initialPin = ctx.PairingService.CurrentPin;

        Assert.True(ctx.PairingService.TryPair(initialPin, "192.168.1.25", out var token1));
        Assert.True(ctx.PairingService.ValidateToken(token1));

        var stateJson = await ctx.Bridge.HandleMessageAsync("""{"id":"pair-1","command":"getPairingState"}""");
        using (var stateDoc = JsonDocument.Parse(stateJson))
        {
            var data = stateDoc.RootElement.GetProperty("data");
            Assert.Equal(initialPin, data.GetProperty("pairingPin").GetString());
            Assert.Equal(1, data.GetProperty("pairedClientCount").GetInt32());
        }

        var revokeJson = await ctx.Bridge.HandleMessageAsync("""{"id":"pair-2","command":"revokePairedDevices"}""");
        using (var revokeDoc = JsonDocument.Parse(revokeJson))
        {
            var data = revokeDoc.RootElement.GetProperty("data");
            Assert.Equal(initialPin, data.GetProperty("pairingPin").GetString());
            Assert.Equal(0, data.GetProperty("pairedClientCount").GetInt32());
        }
        Assert.False(ctx.PairingService.ValidateToken(token1));

        Assert.True(ctx.PairingService.TryPair(initialPin, "192.168.1.26", out var token2));
        var rotateJson = await ctx.Bridge.HandleMessageAsync("""{"id":"pair-3","command":"rotatePairingPin"}""");
        using (var rotateDoc = JsonDocument.Parse(rotateJson))
        {
            var data = rotateDoc.RootElement.GetProperty("data");
            var newPin = data.GetProperty("pairingPin").GetString();
            Assert.NotEqual(initialPin, newPin);
            Assert.Equal(0, data.GetProperty("pairedClientCount").GetInt32());
        }
        Assert.False(ctx.PairingService.ValidateToken(token2));
    }

    [Fact]
    public async Task SetAutoRoleSwitch_PersistsToSettingsStore()
    {
        await using var ctx = await CreateContextAsync();
        Assert.True(ctx.SettingsStore.Load().AutoRoleSwitchEnabled);

        var offJson = await ctx.Bridge.HandleMessageAsync(
            """{"id":"ar-1","command":"setAutoRoleSwitch","payload":{"enabled":false}}""");
        using (var offDoc = JsonDocument.Parse(offJson))
        {
            Assert.True(offDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.False(offDoc.RootElement.GetProperty("data").GetProperty("autoRoleSwitchEnabled").GetBoolean());
        }
        Assert.False(ctx.SettingsStore.Load().AutoRoleSwitchEnabled);

        var onJson = await ctx.Bridge.HandleMessageAsync(
            """{"id":"ar-2","command":"setAutoRoleSwitch","payload":{"enabled":true}}""");
        using (var onDoc = JsonDocument.Parse(onJson))
        {
            Assert.True(onDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.True(onDoc.RootElement.GetProperty("data").GetProperty("autoRoleSwitchEnabled").GetBoolean());
        }
        Assert.True(ctx.SettingsStore.Load().AutoRoleSwitchEnabled);
    }

    [Fact]
    public async Task PasteClipboardText_ReturnsTextAndRejectsEmptyClipboard()
    {
        string? clip = "  My Custom HUD  ";
        await using var ctx = await CreateContextAsync(clipboardReader: () => clip);

        var okJson = await ctx.Bridge.HandleMessageAsync("""{"id":"clip-1","command":"pasteClipboardText"}""");
        using (var okDoc = JsonDocument.Parse(okJson))
        {
            Assert.True(okDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal("My Custom HUD", okDoc.RootElement.GetProperty("data").GetProperty("text").GetString());
        }

        clip = "   ";
        var emptyJson = await ctx.Bridge.HandleMessageAsync("""{"id":"clip-2","command":"pasteClipboardText"}""");
        using (var emptyDoc = JsonDocument.Parse(emptyJson))
        {
            Assert.False(emptyDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal("CLIPBOARD_EMPTY", emptyDoc.RootElement.GetProperty("error").GetProperty("code").GetString());
        }
    }

    private async Task<BridgeTestContext> CreateContextAsync(
        string? initialPassphrase = null,
        int serverPort = 2942,
        Func<string?>? clipboardReader = null)
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        var presetsPath = Path.Combine(_tempDir, "presets.json");
        var snapshotsDir = Path.Combine(_tempDir, "snapshots");

        var passphraseStore = new TestPassphraseStore(initialPassphrase);
        var settingsStore = new SettingsStore(settingsPath);
        var presetStore = new PresetStore(presetsPath);
        var pairingService = new LanPairingService();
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
            SetLanAsync,
            presetStore,
            pairingService,
            SdkFieldCatalog.Default);

        await Task.CompletedTask;
        return new BridgeTestContext(passphraseStore, settingsStore, presetStore, pairingService, telemetryClient, actionService, bridge);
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
            PresetStore presetStore,
            LanPairingService pairingService,
            TelemetryClient telemetryClient,
            ActionService actionService,
            DesktopBridge bridge)
        {
            PassphraseStore = passphraseStore;
            SettingsStore = settingsStore;
            PresetStore = presetStore;
            PairingService = pairingService;
            TelemetryClient = telemetryClient;
            ActionService = actionService;
            Bridge = bridge;
        }

        public TestPassphraseStore PassphraseStore { get; }
        public SettingsStore SettingsStore { get; }
        public PresetStore PresetStore { get; }
        public LanPairingService PairingService { get; }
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
