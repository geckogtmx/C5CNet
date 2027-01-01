using System.Text.Json;
using System.Text.Json.Serialization;
using C5CNet.Core.Actions;
using C5CNet.Core.Config;
using C5CNet.Core.Diagnostics;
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
        "clearPassphrase",
        "triggerAction",
        "refreshActions",
        "exportSnapshot",
        "setLanEnabled"
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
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

    public DesktopBridge(
        IPassphraseStore passphraseStore,
        SettingsStore settingsStore,
        TelemetryClient telemetryClient,
        ActionService actionService,
        DiagnosticsBuffer diagnosticsBuffer,
        SnapshotExporter snapshotExporter,
        Func<string?> readClipboardText,
        Func<LanStatusInfo> getLanStatus,
        Func<bool, CancellationToken, Task<LanStatusInfo>> setLanEnabledAsync)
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
                    "clearPassphrase" => HandleClearPassphrase(),
                    "triggerAction" => await HandleTriggerActionAsync(payload, cancellationToken).ConfigureAwait(false),
                    "refreshActions" => await HandleRefreshActionsAsync(cancellationToken).ConfigureAwait(false),
                    "exportSnapshot" => HandleExportSnapshot(),
                    "setLanEnabled" => await HandleSetLanEnabledAsync(payload, cancellationToken).ConfigureAwait(false),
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
        return new
        {
            hasPassphrase = _passphraseStore.HasPassphrase,
            connectionState = _telemetryClient.State.ToString(),
            actions = _actionService.CachedActions,
            lanEnabled = lan.LanEnabled,
            lanPort = lan.LanPort,
            localUrl = lan.LocalUrl,
            lanUrl = lan.LanUrl,
            lanQrSvg = lan.LanQrSvg,
            serverWarning = lan.ServerWarning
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
