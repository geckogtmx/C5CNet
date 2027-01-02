using System.Diagnostics;
using System.Text.Json;
using C5CNet.Core.Actions;
using C5CNet.Core.Bridge;
using C5CNet.Core.Catalog;
using C5CNet.Core.Config;
using C5CNet.Core.Diagnostics;
using C5CNet.Core.Layout;
using C5CNet.Core.Server;
using C5CNet.Core.Shell;
using C5CNet.Core.Telemetry;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace C5CNet.Host.Shell;

/// <summary>
/// Standard Monitor 2 desktop host window (<c>ADR-020</c>) hosting a single <see cref="WebView2"/> instance
/// with native keyboard activation for direct text input.
/// </summary>
public sealed class MainForm : Form
{
    private const string WebView2DownloadUrl = "https://developer.microsoft.com/en-us/microsoft-edge/webview2/";

    private const string InitialPlaceholderHtml = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="utf-8" />
          <title>C5CNet</title>
          <style>
            body {
              margin: 0;
              padding: 24px;
              font-family: "Segoe UI", system-ui, sans-serif;
              background: #0d1117;
              color: #e6edf3;
            }
            .card {
              max-width: 560px;
              margin: 32px auto;
              padding: 20px 24px;
              border: 1px solid #30363d;
              border-radius: 8px;
              background: #161b22;
            }
            h1 { margin: 0 0 8px; font-size: 20px; }
            p { margin: 8px 0; color: #8b949e; line-height: 1.5; }
            .disclaimer { margin-top: 16px; font-size: 12px; color: #6e7681; }
          </style>
        </head>
        <body>
          <div class="card">
            <h1>C5CNet Desktop Host</h1>
            <p>WebView2 initialized cleanly.</p>
            <p class="disclaimer">Unofficial community tool for Star Citizen. Not affiliated with Cloud Imperium Games.</p>
          </div>
        </body>
        </html>
        """;

    private readonly SettingsStore _settingsStore;
    private readonly DpapiPassphraseStore _passphraseStore;
    private readonly DiagnosticsBuffer _diagnosticsBuffer;
    private readonly SnapshotExporter _snapshotExporter;
    private readonly TelemetryClient _telemetryClient;
    private readonly SdkFieldCatalog _fieldCatalog;
    private readonly PresetStore _presetStore;
    private readonly LanPairingService _pairingService;
    private readonly ActionService _actionService;
    private readonly DesktopBridge _desktopBridge;
    private readonly string _webViewUserDataFolder;
    private readonly WebView2 _webView;
    private readonly SemaphoreSlim _serverGate = new(1, 1);
    private readonly CancellationTokenSource _shutdownCts = new();

    private LocalWebServer? _webServer;
    private string? _lanBindAddress;
    private Task? _framePumpTask;
    private int _actionRefreshInFlight;
    private int _asyncShutdownStarted;
    private bool _asyncShutdownCompleted;

    public MainForm(
        SettingsStore settingsStore,
        string? webViewUserDataFolder = null,
        string? appDataDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(settingsStore);
        _settingsStore = settingsStore;

        var dataDir = string.IsNullOrWhiteSpace(appDataDirectory)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "C5CNet")
            : appDataDirectory;

        _webViewUserDataFolder = string.IsNullOrWhiteSpace(webViewUserDataFolder)
            ? Path.Combine(dataDir, "WebView2")
            : webViewUserDataFolder;

        var initialSettings = _settingsStore.Load();
        _passphraseStore = new DpapiPassphraseStore(Path.Combine(dataDir, "passphrase.dpapi"));
        _diagnosticsBuffer = new DiagnosticsBuffer();
        _snapshotExporter = new SnapshotExporter(Path.Combine(dataDir, "snapshots"));
        _telemetryClient = new TelemetryClient(_passphraseStore, new TelemetryClientOptions
        {
            Host = initialSettings.Host,
            Port = initialSettings.Port
        });
        _telemetryClient.StateChanged += OnTelemetryStateChanged;
        _fieldCatalog = SdkFieldCatalog.Default;
        _presetStore = new PresetStore(Path.Combine(dataDir, "presets.json"));
        _pairingService = new LanPairingService();
        _actionService = new ActionService(_telemetryClient, _fieldCatalog);
        _desktopBridge = new DesktopBridge(
            _passphraseStore,
            _settingsStore,
            _telemetryClient,
            _actionService,
            _diagnosticsBuffer,
            _snapshotExporter,
            ReadClipboardText,
            GetLanStatus,
            SetLanEnabledAsync,
            _presetStore,
            _pairingService,
            _fieldCatalog);

        Text = "C5CNet";
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(WindowPlacement.MinWidth, WindowPlacement.MinHeight);

        _webView = new WebView2
        {
            Dock = DockStyle.Fill
        };
        Controls.Add(_webView);

        ApplySavedWindowBounds(initialSettings);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _ = StartHostAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        SaveCurrentWindowBounds();
        _shutdownCts.Cancel();

        if (!_asyncShutdownCompleted)
        {
            e.Cancel = true;
            if (Interlocked.CompareExchange(ref _asyncShutdownStarted, 1, 0) == 0)
            {
                _ = ShutdownAndCloseAsync();
            }
            return;
        }

        base.OnFormClosing(e);
    }

    private async Task ShutdownAndCloseAsync()
    {
        try
        {
            _telemetryClient.StateChanged -= OnTelemetryStateChanged;
            if (_webView.CoreWebView2 is not null)
            {
                _webView.CoreWebView2.WebMessageReceived -= OnWebMessageReceived;
                _webView.CoreWebView2.Stop();
            }

            var stopTasks = new List<Task>
            {
                _telemetryClient.DisposeAsync().AsTask()
            };

            var server = _webServer;
            _webServer = null;
            if (server is not null)
            {
                server.OnUiPageRequested -= OnWebServerUiPageRequested;
                server.OnPairingChanged -= OnWebServerPairingChanged;
                stopTasks.Add(server.DisposeAsync().AsTask());
            }

            await Task.WhenAny(Task.WhenAll(stopTasks), Task.Delay(TimeSpan.FromSeconds(3))).ConfigureAwait(true);
        }
        catch
        {
            // Never block window exit on shutdown cleanup errors.
        }
        finally
        {
            _asyncShutdownCompleted = true;
            if (!IsDisposed)
            {
                Close();
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _shutdownCts.Cancel();
            _telemetryClient.StateChanged -= OnTelemetryStateChanged;
            if (_webView.CoreWebView2 is not null)
            {
                _webView.CoreWebView2.WebMessageReceived -= OnWebMessageReceived;
            }

            _actionService.Dispose();
            if (!_asyncShutdownCompleted)
            {
                _telemetryClient.DisposeAsync().AsTask().GetAwaiter().GetResult();
                if (_webServer is not null)
                {
                    _webServer.OnUiPageRequested -= OnWebServerUiPageRequested;
                    _webServer.OnPairingChanged -= OnWebServerPairingChanged;
                    _webServer.DisposeAsync().AsTask().GetAwaiter().GetResult();
                    _webServer = null;
                }
            }

            _serverGate.Dispose();
            _shutdownCts.Dispose();
            _webView.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ApplySavedWindowBounds(AppSettings settings)
    {
        var monitors = Screen.AllScreens
            .Select(s => new MonitorWorkArea(
                s.WorkingArea.X,
                s.WorkingArea.Y,
                s.WorkingArea.Width,
                s.WorkingArea.Height,
                s.Primary))
            .ToArray();

        var validated = WindowPlacement.Validate(settings.WindowBounds, monitors);
        Bounds = new Rectangle(validated.X, validated.Y, validated.Width, validated.Height);
    }

    private void SaveCurrentWindowBounds()
    {
        var rect = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        try
        {
            var current = _settingsStore.Load();
            var updated = current with
            {
                WindowBounds = new WindowBounds(rect.X, rect.Y, rect.Width, rect.Height)
            };
            _settingsStore.Save(updated);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Do not block window shutdown if settings storage is temporarily unavailable.
        }
    }

    private async Task StartHostAsync()
    {
        var settings = _settingsStore.Load();
        await RestartWebServerAsync(settings, _shutdownCts.Token);
        await _telemetryClient.StartAsync(_shutdownCts.Token);
        _framePumpTask ??= Task.Run(() => PumpTelemetryFramesAsync(_shutdownCts.Token), CancellationToken.None);
        await InitializeWebViewAsync();
    }

    private async Task PumpTelemetryFramesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var frame in _telemetryClient.Frames.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                if (frame.Diagnostics is not null)
                {
                    _diagnosticsBuffer.Record(frame.Diagnostics);
                }

                _webServer?.NotifyStateChanged();
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown.
        }
    }

    private void OnTelemetryStateChanged(object? sender, ConnectionState state)
    {
        _webServer?.NotifyStateChanged();
        if (state == ConnectionState.ConnectedLive &&
            Interlocked.CompareExchange(ref _actionRefreshInFlight, 1, 0) == 0)
        {
            _ = RefreshActionsOnLiveAsync();
        }
    }

    private async Task RefreshActionsOnLiveAsync()
    {
        try
        {
            var actions = await _actionService.RefreshActionsAsync(_shutdownCts.Token).ConfigureAwait(false);
            PostWebViewMessage(new
            {
                type = "actionsUpdated",
                actions,
                actionsRefreshError = _actionService.LastRefreshError
            });
            _webServer?.NotifyStateChanged();
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown.
        }
        catch (Exception)
        {
            // Keep telemetry loop resilient if action refresh fails cleanly.
        }
        finally
        {
            Interlocked.Exchange(ref _actionRefreshInFlight, 0);
        }
    }

    private async Task InitializeWebViewAsync()
    {
        try
        {
            Directory.CreateDirectory(_webViewUserDataFolder);
            var environment = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: _webViewUserDataFolder);

            await _webView.EnsureCoreWebView2Async(environment);

            if (IsDisposed || _webView.CoreWebView2 is null)
            {
                return;
            }

            _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
            _webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
            await _webView.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache);

            var indexPath = Path.Combine(AppContext.BaseDirectory, "wwwroot", "index.html");
            if (_webServer is { IsListening: true } && File.Exists(indexPath))
            {
                _webView.CoreWebView2.Navigate($"http://127.0.0.1:{_webServer.BoundPort}/");
            }
            else
            {
                _webView.NavigateToString(InitialPlaceholderHtml);
            }
        }
        catch (WebView2RuntimeNotFoundException)
        {
            ShowMissingWebView2RuntimePrompt();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                MessageBox.Show(
                    this,
                    $"Failed to initialize WebView2: {ex.Message}",
                    "C5CNet",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var responseJson = await _desktopBridge.HandleMessageAsync(e.WebMessageAsJson, _shutdownCts.Token);
            if (!IsDisposed && _webView.CoreWebView2 is not null)
            {
                _webView.CoreWebView2.PostWebMessageAsJson(responseJson);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown.
        }
    }

    private string? ReadClipboardText()
    {
        if (InvokeRequired)
        {
            return Invoke(ReadClipboardText);
        }

        return Clipboard.ContainsText() ? Clipboard.GetText() : null;
    }

    private LocalServerStateDto BuildServerState()
    {
        var badge = _telemetryClient.State switch
        {
            ConnectionState.ConnectedLive => "LIVE",
            ConnectionState.Connecting => "CONNECTING",
            ConnectionState.AuthFailed => "AUTH REQUIRED",
            _ => "DISCONNECTED"
        };

        var frame = _telemetryClient.LatestFrame;
        return new LocalServerStateDto(
            ConnectionState: badge,
            StatusDetail: _telemetryClient.LastError,
            Frame: frame,
            ServerTimeUtc: DateTimeOffset.UtcNow,
            DetectedRole: RoleModeDetector.Detect(frame));
    }

    private LanStatusInfo GetLanStatus()
    {
        var settings = _settingsStore.Load();
        var server = _webServer;
        var port = server is { IsListening: true } ? server.BoundPort : settings.LanPort;
        var localUrl = server is { IsListening: true } ? $"http://127.0.0.1:{port}/" : null;
        string? lanUrl = null;
        string? lanQrSvg = null;
        var warning = server?.LastWarning;

        if (settings.LanEnabled && server is { IsListening: true })
        {
            var hasLanBinding = !string.IsNullOrWhiteSpace(_lanBindAddress) &&
                server.BoundUrls.Any(u => u.Contains(_lanBindAddress, StringComparison.OrdinalIgnoreCase));
            if (hasLanBinding)
            {
                lanUrl = $"http://{_lanBindAddress}:{port}/";
                lanQrSvg = QrCodeHelper.GenerateSvg(lanUrl);
            }
            else if (string.IsNullOrWhiteSpace(warning))
            {
                warning = "No active RFC 1918 private IPv4 LAN interface was found.";
            }
        }

        return new LanStatusInfo(
            LanEnabled: settings.LanEnabled,
            LanPort: port,
            LocalUrl: localUrl,
            LanUrl: lanUrl,
            LanQrSvg: lanQrSvg,
            ServerWarning: warning);
    }

    private async Task<LanStatusInfo> SetLanEnabledAsync(bool enabled, CancellationToken cancellationToken)
    {
        var settings = _settingsStore.Load() with { LanEnabled = enabled };
        await RestartWebServerAsync(settings, cancellationToken).ConfigureAwait(false);
        return GetLanStatus();
    }

    private async Task RestartWebServerAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        await _serverGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_webServer is not null)
            {
                _webServer.OnUiPageRequested -= OnWebServerUiPageRequested;
                _webServer.OnPairingChanged -= OnWebServerPairingChanged;
                await _webServer.DisposeAsync().ConfigureAwait(false);
                _webServer = null;
            }

            _lanBindAddress = settings.LanEnabled
                ? LanAddressHelper.GetPreferredPrivateIpv4()?.ToString()
                : null;

            var options = new LocalWebServerOptions
            {
                Port = settings.LanPort,
                LanEnabled = settings.LanEnabled && _lanBindAddress is not null,
                LanBindAddress = _lanBindAddress,
                FallbackToEphemeralLoopbackOnPortCollision = true
            };

            var server = new LocalWebServer(
                options,
                BuildServerState,
                sanitizer: SanitizeHttpPayload,
                actionService: _actionService,
                pairingService: _pairingService,
                fieldCatalog: _fieldCatalog,
                presetStore: _presetStore,
                settingsProvider: _settingsStore.Load);
            server.OnUiPageRequested += OnWebServerUiPageRequested;
            server.OnPairingChanged += OnWebServerPairingChanged;
            await server.StartAsync(cancellationToken).ConfigureAwait(false);
            _webServer = server;
        }
        finally
        {
            _serverGate.Release();
        }
    }

    private static string SanitizeHttpPayload(string json)
    {
        if (json.Contains("Bearer ", StringComparison.OrdinalIgnoreCase) ||
            json.Contains("Users", StringComparison.OrdinalIgnoreCase))
        {
            return SnapshotExporter.Redact(json, passphraseToRedact: null);
        }

        return json;
    }

    private void OnWebServerPairingChanged(int pairedClientCount)
    {
        PostWebViewMessage(new
        {
            type = "pairingChanged",
            pairedClientCount
        });
    }

    private void OnWebServerUiPageRequested(UiPageRequest request)
    {
        PostWebViewMessage(new
        {
            type = "uiPage",
            tab = request.Tab,
            presetId = request.PresetId
        });
    }

    private void PostWebViewMessage(object payload)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        var eventJson = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        void PostToWebView()
        {
            if (!IsDisposed && _webView.CoreWebView2 is not null)
            {
                _webView.CoreWebView2.PostWebMessageAsJson(eventJson);
            }
        }

        try
        {
            if (InvokeRequired)
            {
                BeginInvoke(PostToWebView);
            }
            else
            {
                PostToWebView();
            }
        }
        catch (ObjectDisposedException)
        {
            // Expected during form shutdown.
        }
        catch (InvalidOperationException)
        {
            // Window handle not created or already destroyed.
        }
    }

    private void ShowMissingWebView2RuntimePrompt()
    {
        if (IsDisposed)
        {
            return;
        }

        var result = MessageBox.Show(
            this,
            "Microsoft Edge WebView2 Runtime is required to display the C5CNet dashboard, but it was not found on this PC.\n\n" +
            $"Download it from:\n{WebView2DownloadUrl}\n\n" +
            "Open the Microsoft Edge WebView2 download page in your browser now?",
            "WebView2 Runtime Required",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (result == DialogResult.Yes)
        {
            try
            {
                Process.Start(new ProcessStartInfo(WebView2DownloadUrl)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception)
            {
                // Ignore shell launch failures; the URL was already shown in the dialog text.
            }
        }
    }
}
