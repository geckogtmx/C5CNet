using System.Text.Json;
using System.Text.Json.Serialization;
using C5CNet.Core.Actions;
using C5CNet.Core.Catalog;
using C5CNet.Core.Config;
using C5CNet.Core.Diagnostics;
using C5CNet.Core.Layout;
using C5CNet.Core.Server;
using C5CNet.Core.Telemetry;

namespace C5CNet.Core.Bridge;

/// <summary>
/// Snapshot of local/LAN HTTP server status exposed to the desktop WebView2 shell.
/// </summary>
public sealed record LanStatusInfo(
    bool LanEnabled,
    int LanPort,
    string? LocalUrl,
    string? LanUrl,
    string? LanQrSvg,
    string? ServerWarning);

/// <summary>
/// Allowlisted desktop-only bridge for <c>WebView2.WebMessageReceived</c> (<c>T-01.14</c>).
/// Never exposes passphrase plaintext and is never mounted on <see cref="LocalWebServer"/>.
/// </summary>
public sealed class DesktopBridge
{
    public static readonly IReadOnlySet<string> AllowlistedCommands = new HashSet<string>(StringComparer.Ordinal)
    {
        "getBootstrap",
        "savePassphrase",
        "pastePassphraseFromClipboard",
        "pasteClipboardText",
        "clearPassphrase",
        "triggerAction",
        "refreshActions",
        "exportSnapshot",
        "setLanEnabled",
        "getPresets",
        "saveUserPreset",
        "deleteUserPreset",
        "resetToSuggestedPreset",
        "exportPresetJson",
        "importPresetJson",
        "setAutoRoleSwitch",
        "setActivePreset",
        "getPairingState",
        "rotatePairingPin",
        "revokePairedDevices"
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly JsonSerializerOptions PresetDeserializeOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) }
    };

    private readonly IPassphraseStore _passphraseStore;
    private readonly SettingsStore _settingsStore;
    private readonly TelemetryClient _telemetryClient;
    private readonly ActionService _actionService;
    private readonly DiagnosticsBuffer _diagnosticsBuffer;
    private readonly SnapshotExporter _snapshotExporter;
    private readonly Func<string?> _readClipboardText;
    private readonly Func<LanStatusInfo> _getLanStatus;
    private readonly Func<bool, CancellationToken, Task<LanStatusInfo>> _setLanEnabledAsync;
    private readonly PresetStore? _presetStore;
    private readonly LanPairingService? _pairingService;
    private readonly SdkFieldCatalog _fieldCatalog;

    public DesktopBridge(
        IPassphraseStore passphraseStore,
        SettingsStore settingsStore,
        TelemetryClient telemetryClient,
        ActionService actionService,
        DiagnosticsBuffer diagnosticsBuffer,
        SnapshotExporter snapshotExporter,
        Func<string?> readClipboardText,
        Func<LanStatusInfo> getLanStatus,
        Func<bool, CancellationToken, Task<LanStatusInfo>> setLanEnabledAsync,
        PresetStore? presetStore = null,
        LanPairingService? pairingService = null,
        SdkFieldCatalog? fieldCatalog = null)
    {
        _passphraseStore = passphraseStore ?? throw new ArgumentNullException(nameof(passphraseStore));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _telemetryClient = telemetryClient ?? throw new ArgumentNullException(nameof(telemetryClient));
        _actionService = actionService ?? throw new ArgumentNullException(nameof(actionService));
        _diagnosticsBuffer = diagnosticsBuffer ?? throw new ArgumentNullException(nameof(diagnosticsBuffer));
        _snapshotExporter = snapshotExporter ?? throw new ArgumentNullException(nameof(snapshotExporter));
        _readClipboardText = readClipboardText ?? throw new ArgumentNullException(nameof(readClipboardText));
        _getLanStatus = getLanStatus ?? throw new ArgumentNullException(nameof(getLanStatus));
        _setLanEnabledAsync = setLanEnabledAsync ?? throw new ArgumentNullException(nameof(setLanEnabledAsync));
        _presetStore = presetStore;
        _pairingService = pairingService;
        _fieldCatalog = fieldCatalog ?? SdkFieldCatalog.Default;
    }

    /// <summary>
    /// Processes a single JSON message from <c>WebView2.WebMessageReceived</c> and always returns
    /// structured JSON without throwing.
    /// </summary>
    public async Task<string> HandleMessageAsync(string? rawJson, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return SerializeError(null, null, "MALFORMED_JSON", "Message payload cannot be empty.");
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(rawJson);
        }
        catch (JsonException)
        {
            return SerializeError(null, null, "MALFORMED_JSON", "Message is not valid JSON.");
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return SerializeError(null, null, "MALFORMED_JSON", "Message root must be a JSON object.");
            }

            var root = doc.RootElement;
            string? requestId = TryGetString(root, "id");
            string? command = TryGetString(root, "command");

            if (string.IsNullOrWhiteSpace(command))
            {
                return SerializeError(requestId, null, "INVALID_REQUEST", "Command name is required.");
            }

            if (!AllowlistedCommands.Contains(command))
            {
                return SerializeError(requestId, command, "UNKNOWN_COMMAND", $"Command '{command}' is not allowlisted.");
            }

            root.TryGetProperty("payload", out var payload);

            try
            {
                object data = command switch
                {
                    "getBootstrap" => HandleGetBootstrap(),
                    "savePassphrase" => HandleSavePassphrase(payload),
                    "pastePassphraseFromClipboard" => HandlePastePassphraseFromClipboard(),
                    "pasteClipboardText" => HandlePasteClipboardText(),
                    "clearPassphrase" => HandleClearPassphrase(),
                    "triggerAction" => await HandleTriggerActionAsync(payload, cancellationToken).ConfigureAwait(false),
                    "refreshActions" => await HandleRefreshActionsAsync(cancellationToken).ConfigureAwait(false),
                    "exportSnapshot" => HandleExportSnapshot(),
                    "setLanEnabled" => await HandleSetLanEnabledAsync(payload, cancellationToken).ConfigureAwait(false),
                    "getPresets" => HandleGetPresets(),
                    "saveUserPreset" => HandleSaveUserPreset(payload),
                    "deleteUserPreset" => HandleDeleteUserPreset(payload),
                    "resetToSuggestedPreset" => HandleResetToSuggestedPreset(payload),
                    "exportPresetJson" => HandleExportPresetJson(payload),
                    "importPresetJson" => HandleImportPresetJson(payload),
                    "setAutoRoleSwitch" => HandleSetAutoRoleSwitch(payload),
                    "setActivePreset" => HandleSetActivePreset(payload),
                    "getPairingState" => HandleGetPairingState(),
                    "rotatePairingPin" => HandleRotatePairingPin(),
                    "revokePairedDevices" => HandleRevokePairedDevices(),
                    _ => throw new InvalidOperationException($"Unhandled command '{command}'.")
                };

                return SerializeSuccess(requestId, command, data);
            }
            catch (BridgeArgumentException ex)
            {
                return SerializeError(requestId, command, ex.Code, ex.Message);
            }
            catch (OperationCanceledException)
            {
                return SerializeError(requestId, command, "CANCELLED", "The request was cancelled.");
            }
            catch (Exception)
            {
                return SerializeError(requestId, command, "INTERNAL_ERROR", "An internal error occurred while handling the command.");
            }
        }
    }

    private object HandleGetBootstrap()
    {
        var lan = _getLanStatus();
        var settings = _settingsStore.Load();
        var roleDetail = RoleModeDetector.DetectDetailed(_telemetryClient.LatestFrame);
        return new
        {
            hasPassphrase = _passphraseStore.HasPassphrase,
            connectionState = _telemetryClient.State.ToString(),
            actions = _actionService.CachedActions,
            actionsRefreshError = _actionService.LastRefreshError,
            lanEnabled = lan.LanEnabled,
            lanPort = lan.LanPort,
            localUrl = lan.LocalUrl,
            lanUrl = lan.LanUrl,
            lanQrSvg = lan.LanQrSvg,
            serverWarning = lan.ServerWarning,
            suggestedPresets = SuggestedPresets.All,
            userPresets = _presetStore?.LoadUserPresets() ?? Array.Empty<LayoutPreset>(),
            activePresetId = settings.ActivePresetId,
            autoRoleSwitchEnabled = settings.AutoRoleSwitchEnabled,
            detectedRole = roleDetail.Role,
            detectedRoleDetail = roleDetail,
            pairingPin = _pairingService?.CurrentPin,
            pairedClientCount = _pairingService?.ActiveTokenCount ?? 0,
            fieldCatalog = _fieldCatalog.All
        };
    }

    private object HandleSavePassphrase(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Payload must be a JSON object.");
        }

        var passphrase = TryGetString(payload, "passphrase");
        if (string.IsNullOrWhiteSpace(passphrase))
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Passphrase is required.");
        }

        try
        {
            _passphraseStore.Save(passphrase);
        }
        catch (ArgumentException ex)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", ex.Message);
        }

        _telemetryClient.NotifyPassphraseUpdated();
        return new
        {
            hasPassphrase = _passphraseStore.HasPassphrase,
            connectionState = _telemetryClient.State.ToString()
        };
    }

    private object HandlePastePassphraseFromClipboard()
    {
        var text = _readClipboardText();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new BridgeArgumentException("CLIPBOARD_EMPTY", "Clipboard does not contain a passphrase.");
        }

        try
        {
            _passphraseStore.Save(text);
        }
        catch (ArgumentException ex)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", ex.Message);
        }

        _telemetryClient.NotifyPassphraseUpdated();
        return new
        {
            hasPassphrase = _passphraseStore.HasPassphrase,
            connectionState = _telemetryClient.State.ToString()
        };
    }

    private object HandleClearPassphrase()
    {
        _passphraseStore.Clear();
        _telemetryClient.NotifyPassphraseUpdated();
        return new
        {
            hasPassphrase = _passphraseStore.HasPassphrase,
            connectionState = _telemetryClient.State.ToString()
        };
    }

    private async Task<object> HandleTriggerActionAsync(JsonElement payload, CancellationToken cancellationToken)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Payload must be a JSON object.");
        }

        var actionId = TryGetString(payload, "actionId");
        if (string.IsNullOrWhiteSpace(actionId))
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "actionId is required.");
        }

        uint? holdMs = null;
        if (payload.TryGetProperty("holdMs", out var holdElem) && holdElem.ValueKind != JsonValueKind.Null)
        {
            if (holdElem.ValueKind != JsonValueKind.Number || !holdElem.TryGetUInt32(out var parsedHold))
            {
                throw new BridgeArgumentException("INVALID_ARGUMENT", "holdMs must be a non-negative integer.");
            }

            holdMs = parsedHold;
        }

        var result = await _actionService
            .TriggerAsync(actionId, ActionOrigin.DirectUserClick, holdMs, cancellationToken)
            .ConfigureAwait(false);

        return new
        {
            status = result.Status.ToString(),
            succeeded = result.Succeeded,
            actionName = result.ActionName,
            message = result.Message
        };
    }

    private async Task<object> HandleRefreshActionsAsync(CancellationToken cancellationToken)
    {
        var actions = await _actionService.RefreshActionsAsync(cancellationToken).ConfigureAwait(false);
        return new { actions, error = _actionService.LastRefreshError };
    }

    private object HandleExportSnapshot()
    {
        string? passphraseToRedact = null;
        if (_passphraseStore.HasPassphrase)
        {
            try
            {
                passphraseToRedact = _passphraseStore.Load();
            }
            catch
            {
                // Snapshot export still proceeds even if DPAPI read fails.
            }
        }

        var actionIds = _actionService.CachedActions
            .Select(a => a.ActionName)
            .ToArray();

        var path = _snapshotExporter.Export(new SnapshotExportInput(
            LatestFrame: _telemetryClient.LatestFrame,
            DiscoveredActionIds: actionIds,
            DiagnosticsSummary: _diagnosticsBuffer.GetSummary(),
            PassphraseToRedact: passphraseToRedact));

        return new { filePath = path };
    }

    private async Task<object> HandleSetLanEnabledAsync(JsonElement payload, CancellationToken cancellationToken)
    {
        if (payload.ValueKind != JsonValueKind.Object ||
            !payload.TryGetProperty("enabled", out var enabledElem) ||
            (enabledElem.ValueKind != JsonValueKind.True && enabledElem.ValueKind != JsonValueKind.False))
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "enabled boolean is required.");
        }

        var enabled = enabledElem.GetBoolean();
        var current = _settingsStore.Load();
        if (current.LanEnabled != enabled)
        {
            _settingsStore.Save(current with { LanEnabled = enabled });
        }

        var lan = await _setLanEnabledAsync(enabled, cancellationToken).ConfigureAwait(false);
        return new
        {
            lanEnabled = lan.LanEnabled,
            lanPort = lan.LanPort,
            localUrl = lan.LocalUrl,
            lanUrl = lan.LanUrl,
            lanQrSvg = lan.LanQrSvg,
            serverWarning = lan.ServerWarning
        };
    }

    private object HandleGetPresets()
    {
        var settings = _settingsStore.Load();
        return new
        {
            suggestedPresets = SuggestedPresets.All,
            userPresets = _presetStore?.LoadUserPresets() ?? Array.Empty<LayoutPreset>(),
            activePresetId = settings.ActivePresetId,
            autoRoleSwitchEnabled = settings.AutoRoleSwitchEnabled
        };
    }

    private object HandleSaveUserPreset(JsonElement payload)
    {
        var store = RequirePresetStore();
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Payload must be a JSON object.");
        }

        var presetElement = payload.TryGetProperty("preset", out var nestedPreset) && nestedPreset.ValueKind == JsonValueKind.Object
            ? nestedPreset
            : payload;

        LayoutPreset? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<LayoutPreset>(presetElement.GetRawText(), PresetDeserializeOptions);
        }
        catch (JsonException ex)
        {
            throw new BridgeArgumentException("INVALID_PRESET", $"Invalid preset JSON: {ex.Message}");
        }

        if (parsed is null)
        {
            throw new BridgeArgumentException("INVALID_PRESET", "Preset payload is required.");
        }

        LayoutPreset saved;
        try
        {
            saved = store.SaveUserPreset(parsed);
        }
        catch (ArgumentException ex)
        {
            throw new BridgeArgumentException("INVALID_PRESET", ex.Message);
        }

        var settings = _settingsStore.Load();
        if (TryGetBool(payload, "activate") == true &&
            !string.Equals(settings.ActivePresetId, saved.Id, StringComparison.OrdinalIgnoreCase))
        {
            settings = settings with { ActivePresetId = saved.Id };
            _settingsStore.Save(settings);
        }

        return new
        {
            preset = saved,
            userPresets = store.LoadUserPresets(),
            activePresetId = settings.ActivePresetId
        };
    }

    private object HandleDeleteUserPreset(JsonElement payload)
    {
        var store = RequirePresetStore();
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Payload must be a JSON object.");
        }

        var id = TryGetString(payload, "id");
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Preset id is required.");
        }

        var deleted = store.DeleteUserPreset(id);
        var settings = _settingsStore.Load();
        if (deleted && string.Equals(settings.ActivePresetId, id.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            settings = settings with { ActivePresetId = null };
            _settingsStore.Save(settings);
        }

        return new
        {
            deleted,
            id = id.Trim(),
            userPresets = store.LoadUserPresets(),
            activePresetId = settings.ActivePresetId
        };
    }

    private object HandleResetToSuggestedPreset(JsonElement payload)
    {
        var store = RequirePresetStore();
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Payload must be a JSON object.");
        }

        var id = TryGetString(payload, "id") ?? TryGetString(payload, "suggestedId");
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Suggested preset id is required.");
        }

        var reset = store.ResetToSuggested(id);
        if (reset is null)
        {
            throw new BridgeArgumentException("NOT_FOUND", $"Suggested preset '{id}' was not found.");
        }

        return new
        {
            preset = reset,
            userPresets = store.LoadUserPresets()
        };
    }

    private object HandleExportPresetJson(JsonElement payload)
    {
        var store = RequirePresetStore();
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Payload must be a JSON object.");
        }

        var id = TryGetString(payload, "id");
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Preset id is required.");
        }

        var json = store.ExportPresetJson(id);
        if (json is null)
        {
            throw new BridgeArgumentException("NOT_FOUND", $"Preset '{id}' was not found.");
        }

        return new
        {
            id = id.Trim(),
            json
        };
    }

    private object HandleImportPresetJson(JsonElement payload)
    {
        var store = RequirePresetStore();
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Payload must be a JSON object.");
        }

        var json = TryGetString(payload, "json");
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Preset JSON string is required.");
        }

        var result = store.ImportPresetJson(json);
        if (!result.Succeeded || result.Preset is null)
        {
            throw new BridgeArgumentException("INVALID_PRESET", result.Error ?? "Invalid preset JSON.");
        }

        var settings = _settingsStore.Load();
        if (TryGetBool(payload, "activate") == true &&
            !string.Equals(settings.ActivePresetId, result.Preset.Id, StringComparison.OrdinalIgnoreCase))
        {
            settings = settings with { ActivePresetId = result.Preset.Id };
            _settingsStore.Save(settings);
        }

        return new
        {
            preset = result.Preset,
            userPresets = store.LoadUserPresets(),
            activePresetId = settings.ActivePresetId
        };
    }

    private object HandleSetAutoRoleSwitch(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object ||
            TryGetBool(payload, "enabled") is not { } enabled)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "enabled boolean is required.");
        }

        var current = _settingsStore.Load();
        var activePresetId = current.ActivePresetId;
        if (payload.TryGetProperty("activePresetId", out var presetIdElem))
        {
            activePresetId = presetIdElem.ValueKind == JsonValueKind.String
                ? (string.IsNullOrWhiteSpace(presetIdElem.GetString()) ? null : presetIdElem.GetString()!.Trim())
                : presetIdElem.ValueKind == JsonValueKind.Null
                    ? null
                    : throw new BridgeArgumentException("INVALID_ARGUMENT", "activePresetId must be a string or null.");
        }

        var updated = current with
        {
            AutoRoleSwitchEnabled = enabled,
            ActivePresetId = activePresetId
        };
        if (!Equals(updated, current))
        {
            _settingsStore.Save(updated);
        }

        return new
        {
            autoRoleSwitchEnabled = updated.AutoRoleSwitchEnabled,
            activePresetId = updated.ActivePresetId
        };
    }

    private object HandleSetActivePreset(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new BridgeArgumentException("INVALID_ARGUMENT", "Payload must be a JSON object.");
        }

        string? presetId = null;
        if (payload.TryGetProperty("presetId", out var prop) && prop.ValueKind != JsonValueKind.Null)
        {
            if (prop.ValueKind != JsonValueKind.String)
            {
                throw new BridgeArgumentException("INVALID_ARGUMENT", "presetId must be a string or null.");
            }

            var raw = prop.GetString();
            if (!string.IsNullOrWhiteSpace(raw))
            {
                var trimmed = raw.Trim();
                var exists = SuggestedPresets.GetById(trimmed) is not null ||
                    (_presetStore?.LoadUserPresets().Any(p => string.Equals(p.Id, trimmed, StringComparison.OrdinalIgnoreCase)) ?? false);
                if (!exists)
                {
                    throw new BridgeArgumentException("NOT_FOUND", $"Preset '{trimmed}' was not found.");
                }

                presetId = trimmed;
            }
        }

        var current = _settingsStore.Load();
        var updated = current with { ActivePresetId = presetId };
        if (!Equals(updated, current))
        {
            _settingsStore.Save(updated);
        }

        return new
        {
            activePresetId = updated.ActivePresetId
        };
    }

    private object HandlePasteClipboardText()
    {
        var text = _readClipboardText();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new BridgeArgumentException("CLIPBOARD_EMPTY", "Clipboard does not contain text.");
        }

        return new { text = text.Trim() };
    }

    private object HandleGetPairingState()
    {
        var pairing = RequirePairingService();
        return new
        {
            pairingPin = pairing.CurrentPin,
            pairedClientCount = pairing.ActiveTokenCount
        };
    }

    private object HandleRotatePairingPin()
    {
        var pairing = RequirePairingService();
        var newPin = pairing.RotatePin();
        return new
        {
            pairingPin = newPin,
            pairedClientCount = pairing.ActiveTokenCount
        };
    }

    private object HandleRevokePairedDevices()
    {
        var pairing = RequirePairingService();
        pairing.RevokeAll();
        return new
        {
            pairingPin = pairing.CurrentPin,
            pairedClientCount = pairing.ActiveTokenCount
        };
    }

    private PresetStore RequirePresetStore()
        => _presetStore ?? throw new BridgeArgumentException("PRESET_STORE_UNAVAILABLE", "Preset store is not configured.");

    private LanPairingService RequirePairingService()
        => _pairingService ?? throw new BridgeArgumentException("PAIRING_UNAVAILABLE", "LAN pairing service is not configured.");

    private static bool? TryGetBool(JsonElement obj, string propertyName)
    {
        if (!obj.TryGetProperty(propertyName, out var prop))
        {
            return null;
        }

        return prop.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
    }

    private static string? TryGetString(JsonElement obj, string propertyName)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return prop.GetString();
    }

    private static string SerializeSuccess(string? requestId, string command, object data)
    {
        var response = new
        {
            id = requestId,
            ok = true,
            command,
            data
        };
        return JsonSerializer.Serialize(response, JsonOptions);
    }

    private static string SerializeError(string? requestId, string? command, string code, string message)
    {
        var response = new
        {
            id = requestId,
            ok = false,
            command,
            error = new { code, message }
        };
        return JsonSerializer.Serialize(response, JsonOptions);
    }

    private sealed class BridgeArgumentException : Exception
    {
        public BridgeArgumentException(string code, string message)
            : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}
