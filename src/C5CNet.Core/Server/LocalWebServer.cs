using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using C5CNet.Core.Actions;
using C5CNet.Core.Catalog;
using C5CNet.Core.Config;
using C5CNet.Core.Layout;
using C5CNet.Core.Telemetry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace C5CNet.Core.Server;

/// <summary>
/// Configuration for <see cref="LocalWebServer"/>.
/// </summary>
public sealed record LocalWebServerOptions
{
    public int Port { get; init; } = AppSettings.DefaultLanPort;
    public bool LanEnabled { get; init; }
    public string? LanBindAddress { get; init; }
    public string WwwRootPath { get; init; } = Path.Combine(AppContext.BaseDirectory, "wwwroot");
    public int MaxSseHz { get; init; } = 20;
    public bool FallbackToEphemeralLoopbackOnPortCollision { get; init; }
}

/// <summary>
/// Result of starting <see cref="LocalWebServer"/>.
/// </summary>
public sealed record LocalWebServerStartResult(
    bool IsListening,
    int BoundPort,
    IReadOnlyList<string> BoundUrls,
    string? WarningMessage);

/// <summary>
/// Read-only state payload served by <c>GET /api/state</c> and <c>GET /api/stream</c>.
/// Contains zero passphrase or secret fields.
/// </summary>
public sealed record LocalServerStateDto(
    string ConnectionState,
    string? StatusDetail,
    TelemetryFrame? Frame,
    DateTimeOffset ServerTimeUtc,
    string? DetectedRole = null);

/// <summary>
/// Request payload emitted when <c>POST /api/ui/page</c> asks Monitor 2 to switch tabs or presets.
/// </summary>
public sealed record UiPageRequest(
    string? Tab = null,
    string? PresetId = null);

/// <summary>
/// Local HTTP + SSE server for Monitor 2, loopback Stream Deck HTTP endpoints (<c>CTRL-03</c>),
/// and PIN-paired private-LAN tablet display/actions (<c>ADR-018</c>).
/// </summary>
public sealed class LocalWebServer : IAsyncDisposable
{
    private const int MaxJsonBodyBytes = 4096;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly JsonSerializerOptions JsonReadOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly IReadOnlyDictionary<string, string> MimeTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".html"] = "text/html; charset=utf-8",
            [".css"] = "text/css; charset=utf-8",
            [".js"] = "application/javascript; charset=utf-8",
            [".json"] = "application/json; charset=utf-8",
            [".svg"] = "image/svg+xml",
            [".png"] = "image/png",
            [".ico"] = "image/x-icon"
        };

    private static readonly byte[] SsePrefix = "event: state\ndata: "u8.ToArray();
    private static readonly byte[] SseSuffix = "\n\n"u8.ToArray();

    private const string FallbackHtml = """
        <!DOCTYPE html>
        <html lang="en">
        <head><meta charset="utf-8"><title>C5CNet</title></head>
        <body>
          <h1>C5CNet Local Telemetry</h1>
          <p>UI assets not found in wwwroot/.</p>
          <footer>Unofficial, independent community tool. Not affiliated with or endorsed by Cloud Imperium Games or Roberts Space Industries.</footer>
        </body>
        </html>
        """;

    private readonly LocalWebServerOptions _options;
    private readonly Func<LocalServerStateDto> _stateProvider;
    private readonly Func<string, string>? _sanitizer;
    private readonly ActionService? _actionService;
    private readonly LanPairingService? _pairingService;
    private readonly SdkFieldCatalog _fieldCatalog;
    private readonly PresetStore? _presetStore;
    private readonly Func<AppSettings>? _settingsProvider;
    private readonly Action<UiPageRequest>? _onUiPageRequested;
    private readonly object _subscribersLock = new();
    private readonly List<Channel<byte[]>> _subscribers = [];

    private IWebHost? _host;
    private CancellationTokenSource? _shutdownCts;

    public LocalWebServer(
        LocalWebServerOptions options,
        Func<LocalServerStateDto> stateProvider,
        Func<string, string>? sanitizer = null,
        ActionService? actionService = null,
        LanPairingService? pairingService = null,
        SdkFieldCatalog? fieldCatalog = null,
        Action<UiPageRequest>? onUiPageRequested = null,
        PresetStore? presetStore = null,
        Func<AppSettings>? settingsProvider = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _stateProvider = stateProvider ?? throw new ArgumentNullException(nameof(stateProvider));
        _sanitizer = sanitizer;
        _actionService = actionService;
        _pairingService = pairingService;
        _fieldCatalog = fieldCatalog ?? SdkFieldCatalog.Default;
        _onUiPageRequested = onUiPageRequested;
        _presetStore = presetStore;
        _settingsProvider = settingsProvider;

        if (_options.MaxSseHz <= 0 || _options.MaxSseHz > 20)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "MaxSseHz must be between 1 and 20 Hz.");
        }

        if (_options.Port < 0 || _options.Port > 65535)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "Port must be between 0 and 65535.");
        }

        if (_options.LanEnabled && !string.IsNullOrWhiteSpace(_options.LanBindAddress))
        {
            if (!TryParsePrivateIpv4(_options.LanBindAddress, out _))
            {
                throw new ArgumentException(
                    "LanBindAddress must be an explicit RFC 1918 private IPv4 address (10.x, 172.16-31.x, 192.168.x).",
                    nameof(options));
            }
        }
    }

    public bool IsListening { get; private set; }
    public int BoundPort { get; private set; }
    public IReadOnlyList<string> BoundUrls { get; private set; } = Array.Empty<string>();
    public string? LastWarning { get; private set; }

    /// <summary>
    /// Raised when a loopback or paired LAN client posts to <c>/api/ui/page</c>.
    /// Never affects Stream Deck profiles (<c>ADR-005</c>).
    /// </summary>
    public event Action<UiPageRequest>? OnUiPageRequested;

    /// <summary>
    /// Raised when a LAN client pairs successfully via <c>POST /api/pair</c>.
    /// </summary>
    public event Action<int>? OnPairingChanged;

    /// <summary>
    /// Internal test seam for simulating non-loopback LAN clients in offline unit tests.
    /// Always <see langword="null"/> in production.
    /// </summary>
    internal Func<HttpContext, IPAddress?>? RemoteIpResolver { get; set; }

    /// <summary>
    /// Validates that <paramref name="addressText"/> is an explicit RFC 1918 private IPv4 address.
    /// </summary>
    public static bool TryParsePrivateIpv4(string? addressText, out IPAddress? address)
    {
        address = null;
        if (string.IsNullOrWhiteSpace(addressText))
        {
            return false;
        }

        if (!IPAddress.TryParse(addressText.Trim(), out var parsed) ||
            !LanAddressHelper.IsPrivateIpv4(parsed))
        {
            return false;
        }

        address = parsed;
        return true;
    }

    public async Task<LocalWebServerStartResult> StartAsync(CancellationToken cancellationToken = default)
    {
        if (_host is not null)
        {
            return new LocalWebServerStartResult(IsListening, BoundPort, BoundUrls, LastWarning);
        }

        IPAddress? lanIp = null;
        if (_options.LanEnabled && !string.IsNullOrWhiteSpace(_options.LanBindAddress))
        {
            TryParsePrivateIpv4(_options.LanBindAddress, out lanIp);
        }

        var host = BuildKestrelHost(lanIp, _options.Port);
        _shutdownCts = new CancellationTokenSource();
        string? warning = null;

        try
        {
            await host.StartAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (lanIp is not null && IsLanBindUnavailable(ex))
        {
            host.Dispose();
            warning = $"LAN interface {lanIp}:{_options.Port} unavailable; running loopback only (127.0.0.1:{_options.Port}).";
            host = BuildKestrelHost(null, _options.Port);
            try
            {
                await host.StartAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception innerEx) when (IsAddressInUse(innerEx))
            {
                host.Dispose();
                var fallback = await TryStartEphemeralFallbackAsync(cancellationToken).ConfigureAwait(false);
                if (fallback is null)
                {
                    _shutdownCts.Dispose();
                    _shutdownCts = null;
                    return HandlePortCollision();
                }

                (host, warning) = fallback.Value;
            }
        }
        catch (Exception ex) when (IsAddressInUse(ex))
        {
            host.Dispose();
            var fallback = await TryStartEphemeralFallbackAsync(cancellationToken).ConfigureAwait(false);
            if (fallback is null)
            {
                _shutdownCts.Dispose();
                _shutdownCts = null;
                return HandlePortCollision();
            }

            (host, warning) = fallback.Value;
        }

        _host = host;
        var addresses = host.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()?.Addresses;

        var urls = addresses?.ToArray() ?? [$"http://127.0.0.1:{_options.Port}"];
        var actualPort = _options.Port;
        if (urls.Length > 0 && Uri.TryCreate(urls[0], UriKind.Absolute, out var firstUri))
        {
            actualPort = firstUri.Port;
        }

        IsListening = true;
        BoundPort = actualPort;
        BoundUrls = urls;
        LastWarning = warning;

        return new LocalWebServerStartResult(true, BoundPort, BoundUrls, LastWarning);
    }

    private async Task<(IWebHost Host, string Warning)?> TryStartEphemeralFallbackAsync(CancellationToken cancellationToken)
    {
        if (!_options.FallbackToEphemeralLoopbackOnPortCollision || _options.Port == 0)
        {
            return null;
        }

        var fallbackHost = BuildKestrelHost(null, port: 0);
        try
        {
            await fallbackHost.StartAsync(cancellationToken).ConfigureAwait(false);
            var boundAddr = fallbackHost.Services.GetRequiredService<IServer>()
                .Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault();
            var boundPort = boundAddr is not null && Uri.TryCreate(boundAddr, UriKind.Absolute, out var uri)
                ? uri.Port
                : 0;
            var msg = $"Port {_options.Port} is already in use; running Monitor 2 on loopback port {boundPort} only (LAN & default port {_options.Port} unavailable).";
            return (fallbackHost, msg);
        }
        catch
        {
            fallbackHost.Dispose();
            return null;
        }
    }

    private IWebHost BuildKestrelHost(IPAddress? lanIp, int port)
    {
        return new WebHostBuilder()
            .UseKestrel(kestrel =>
            {
                kestrel.Listen(IPAddress.Loopback, port);
                if (lanIp is not null)
                {
                    kestrel.Listen(lanIp, port);
                }
            })
            .Configure(app => app.Run(HandleRequestAsync))
            .Build();
    }

    private LocalWebServerStartResult HandlePortCollision()
    {
        IsListening = false;
        BoundPort = 0;
        BoundUrls = Array.Empty<string>();
        LastWarning = $"Port {_options.Port} is already in use. Local web server is disabled.";
        return new LocalWebServerStartResult(false, 0, BoundUrls, LastWarning);
    }

    /// <summary>
    /// Notifies connected SSE clients that new state is available.
    /// </summary>
    public void NotifyStateChanged()
    {
        List<Channel<byte[]>> snapshot;
        lock (_subscribersLock)
        {
            if (_subscribers.Count == 0)
            {
                return;
            }
            snapshot = [.. _subscribers];
        }

        var payload = SerializeSanitizedJsonBytes(_stateProvider());
        foreach (var channel in snapshot)
        {
            channel.Writer.TryWrite(payload);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_shutdownCts is not null)
        {
            await _shutdownCts.CancelAsync().ConfigureAwait(false);
        }

        lock (_subscribersLock)
        {
            foreach (var ch in _subscribers)
            {
                ch.Writer.TryComplete();
            }
            _subscribers.Clear();
        }

        if (_host is not null)
        {
            await _host.StopAsync(cancellationToken).ConfigureAwait(false);
            _host.Dispose();
            _host = null;
        }

        _shutdownCts?.Dispose();
        _shutdownCts = null;
        IsListening = false;
        BoundPort = 0;
        BoundUrls = Array.Empty<string>();
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
    }

    private async Task HandleRequestAsync(HttpContext context)
    {
        var method = context.Request.Method;
        var isGetOrHead = HttpMethods.IsGet(method) || HttpMethods.IsHead(method);
        var isPost = HttpMethods.IsPost(method);

        if (!isGetOrHead && !isPost)
        {
            await WriteMethodNotAllowedAsync(context, "GET, HEAD, POST", "Method not allowed.").ConfigureAwait(false);
            return;
        }

        var path = context.Request.Path.Value ?? "/";

        if (isPost)
        {
            if (string.Equals(path, "/api/pair", StringComparison.OrdinalIgnoreCase))
            {
                await HandlePairAsync(context).ConfigureAwait(false);
                return;
            }

            if (string.Equals(path, "/api/ui/page", StringComparison.OrdinalIgnoreCase))
            {
                await HandleUiPageAsync(context).ConfigureAwait(false);
                return;
            }

            if (TryMatchTriggerActionRoute(path, out var rawActionSegment))
            {
                if (string.IsNullOrWhiteSpace(rawActionSegment) || rawActionSegment.Contains('/', StringComparison.Ordinal))
                {
                    await WriteJsonAsync(
                        context,
                        StatusCodes.Status404NotFound,
                        new ErrorResponse("Action name is missing or invalid.")).ConfigureAwait(false);
                    return;
                }

                var actionName = Uri.UnescapeDataString(rawActionSegment);
                await HandleTriggerActionAsync(context, actionName).ConfigureAwait(false);
                return;
            }

            await WriteMethodNotAllowedAsync(
                context,
                "GET, HEAD",
                "Method not allowed. Only pairing, action trigger, and UI page endpoints accept POST.").ConfigureAwait(false);
            return;
        }

        if (string.Equals(path, "/api/state", StringComparison.OrdinalIgnoreCase))
        {
            await WriteJsonAsync(context, StatusCodes.Status200OK, _stateProvider(), isHead: HttpMethods.IsHead(method))
                .ConfigureAwait(false);
            return;
        }

        if (string.Equals(path, "/api/stream", StringComparison.OrdinalIgnoreCase))
        {
            if (HttpMethods.IsHead(method))
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "text/event-stream; charset=utf-8";
                context.Response.Headers.CacheControl = "no-cache";
                return;
            }

            await HandleSseAsync(context).ConfigureAwait(false);
            return;
        }

        if (string.Equals(path, "/api/actions", StringComparison.OrdinalIgnoreCase))
        {
            await HandleGetActionsAsync(context, HttpMethods.IsHead(method)).ConfigureAwait(false);
            return;
        }

        if (string.Equals(path, "/api/presets", StringComparison.OrdinalIgnoreCase))
        {
            await HandleGetPresetsAsync(context, HttpMethods.IsHead(method)).ConfigureAwait(false);
            return;
        }

        if (path.StartsWith("/api/field/", StringComparison.OrdinalIgnoreCase))
        {
            var rawFieldSegment = path["/api/field/".Length..];
            await HandleGetFieldAsync(context, rawFieldSegment, HttpMethods.IsHead(method)).ConfigureAwait(false);
            return;
        }

        if (string.Equals(path, "/api/pair", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(path, "/api/ui/page", StringComparison.OrdinalIgnoreCase) ||
            TryMatchTriggerActionRoute(path, out _))
        {
            await WriteMethodNotAllowedAsync(context, "POST", "Method not allowed. Use POST for this route.").ConfigureAwait(false);
            return;
        }

        await HandleStaticFileAsync(context, path, HttpMethods.IsHead(method)).ConfigureAwait(false);
    }

    private async Task HandleGetActionsAsync(HttpContext context, bool isHead)
    {
        var actions = _actionService?.CachedActions ?? Array.Empty<ActionDescriptor>();
        var groups = _actionService?.GetGroupedActions() ?? Array.Empty<ActionCategoryGroup>();

        var payload = new ActionsCatalogResponse(
            Actions: actions,
            Groups: groups,
            Fields: _fieldCatalog.All,
            RefreshError: _actionService?.LastRefreshError,
            ServerTimeUtc: DateTimeOffset.UtcNow);

        await WriteJsonAsync(context, StatusCodes.Status200OK, payload, isHead: isHead).ConfigureAwait(false);
    }

    private async Task HandleGetPresetsAsync(HttpContext context, bool isHead)
    {
        var settings = _settingsProvider?.Invoke();
        var payload = new PresetsCatalogResponse(
            SuggestedPresets: SuggestedPresets.All,
            UserPresets: _presetStore?.LoadUserPresets() ?? Array.Empty<LayoutPreset>(),
            ActivePresetId: settings?.ActivePresetId,
            AutoRoleSwitchEnabled: settings?.AutoRoleSwitchEnabled ?? false);

        await WriteJsonAsync(context, StatusCodes.Status200OK, payload, isHead: isHead).ConfigureAwait(false);
    }

    private async Task HandleGetFieldAsync(HttpContext context, string rawFieldSegment, bool isHead)
    {
        if (string.IsNullOrWhiteSpace(rawFieldSegment) || rawFieldSegment.Contains('/', StringComparison.Ordinal))
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status404NotFound,
                new ErrorResponse("Unknown field id."),
                isHead: isHead).ConfigureAwait(false);
            return;
        }

        var fieldId = Uri.UnescapeDataString(rawFieldSegment);
        if (!_fieldCatalog.TryGetById(fieldId, out _))
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status404NotFound,
                new ErrorResponse("Unknown field id."),
                isHead: isHead).ConfigureAwait(false);
            return;
        }

        var snapshot = _fieldCatalog.Evaluate(fieldId, _stateProvider().Frame);
        await WriteJsonAsync(context, StatusCodes.Status200OK, snapshot, isHead: isHead).ConfigureAwait(false);
    }

    private async Task HandlePairAsync(HttpContext context)
    {
        if (_pairingService is null)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status503ServiceUnavailable,
                new ErrorResponse("LAN pairing service is not configured.")).ConfigureAwait(false);
            return;
        }

        var (bodyStatus, request) = await ReadJsonBodyAsync<PairRequest>(context).ConfigureAwait(false);
        if (bodyStatus == BodyReadStatus.TooLarge)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status413PayloadTooLarge,
                new ErrorResponse("Request body exceeds maximum size.")).ConfigureAwait(false);
            return;
        }

        if (bodyStatus == BodyReadStatus.InvalidJson)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status400BadRequest,
                new ErrorResponse("Invalid JSON request body.")).ConfigureAwait(false);
            return;
        }

        if (bodyStatus == BodyReadStatus.Empty || string.IsNullOrWhiteSpace(request?.Pin))
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status400BadRequest,
                new ErrorResponse("Pairing PIN is required.")).ConfigureAwait(false);
            return;
        }

        var clientKey = ResolveRemoteIp(context)?.ToString() ?? "anonymous";
        var result = _pairingService.AttemptPair(request.Pin, clientKey);

        switch (result.Outcome)
        {
            case PairingOutcome.Success when !string.IsNullOrEmpty(result.Token):
                OnPairingChanged?.Invoke(_pairingService.ActiveTokenCount);
                await WriteJsonAsync(
                    context,
                    StatusCodes.Status200OK,
                    new PairResponse(result.Token)).ConfigureAwait(false);
                break;

            case PairingOutcome.LockedOut:
            {
                var retrySeconds = Math.Max(1, (int)Math.Ceiling((result.RetryAfter ?? LanPairingService.DefaultLockoutDuration).TotalSeconds));
                context.Response.Headers.RetryAfter = retrySeconds.ToString(CultureInfo.InvariantCulture);
                await WriteJsonAsync(
                    context,
                    StatusCodes.Status429TooManyRequests,
                    new ErrorResponse("Too many failed PIN attempts. Try again later.", retrySeconds)).ConfigureAwait(false);
                break;
            }

            default:
                await WriteJsonAsync(
                    context,
                    StatusCodes.Status401Unauthorized,
                    new ErrorResponse("Invalid pairing PIN.")).ConfigureAwait(false);
                break;
        }
    }

    private async Task HandleTriggerActionAsync(HttpContext context, string actionName)
    {
        var (authorized, origin) = await AuthorizeActionOrUiAsync(context).ConfigureAwait(false);
        if (!authorized)
        {
            return;
        }

        if (_actionService is null)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status503ServiceUnavailable,
                new ErrorResponse("Action service is not configured.")).ConfigureAwait(false);
            return;
        }

        var (bodyStatus, body) = await ReadJsonBodyAsync<TriggerActionRequest>(context).ConfigureAwait(false);
        if (bodyStatus == BodyReadStatus.TooLarge)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status413PayloadTooLarge,
                new ErrorResponse("Request body exceeds maximum size.")).ConfigureAwait(false);
            return;
        }

        if (bodyStatus == BodyReadStatus.InvalidJson)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status400BadRequest,
                new ErrorResponse("Invalid JSON request body.")).ConfigureAwait(false);
            return;
        }

        if (body?.HoldMs is < 0)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status400BadRequest,
                new ErrorResponse("holdMs must be non-negative.")).ConfigureAwait(false);
            return;
        }

        uint? holdMs = body?.HoldMs is { } ms
            ? (uint)Math.Min(ms, uint.MaxValue)
            : null;

        var result = await _actionService
            .TriggerAsync(actionName, origin, holdMs, context.RequestAborted)
            .ConfigureAwait(false);

        var statusCode = MapActionStatusToHttp(result.Status);
        var payload = new ActionTriggerResponse(
            result.Succeeded,
            result.Status.ToString(),
            result.ActionName,
            result.Message);

        await WriteJsonAsync(context, statusCode, payload).ConfigureAwait(false);
    }

    private async Task HandleUiPageAsync(HttpContext context)
    {
        var (authorized, _) = await AuthorizeActionOrUiAsync(context).ConfigureAwait(false);
        if (!authorized)
        {
            return;
        }

        var (bodyStatus, body) = await ReadJsonBodyAsync<UiPageRequest>(context).ConfigureAwait(false);
        if (bodyStatus == BodyReadStatus.TooLarge)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status413PayloadTooLarge,
                new ErrorResponse("Request body exceeds maximum size.")).ConfigureAwait(false);
            return;
        }

        if (bodyStatus == BodyReadStatus.InvalidJson)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status400BadRequest,
                new ErrorResponse("Invalid JSON request body.")).ConfigureAwait(false);
            return;
        }

        var tab = string.IsNullOrWhiteSpace(body?.Tab) ? null : body.Tab.Trim();
        var presetId = string.IsNullOrWhiteSpace(body?.PresetId) ? null : body.PresetId.Trim();
        if (tab is null && presetId is null)
        {
            await WriteJsonAsync(
                context,
                StatusCodes.Status400BadRequest,
                new ErrorResponse("Either 'tab' or 'presetId' is required.")).ConfigureAwait(false);
            return;
        }

        var pageRequest = new UiPageRequest(tab, presetId);
        _onUiPageRequested?.Invoke(pageRequest);
        OnUiPageRequested?.Invoke(pageRequest);

        await WriteJsonAsync(
            context,
            StatusCodes.Status200OK,
            new UiPageResponse(true, tab, presetId)).ConfigureAwait(false);
    }

    private async Task<(bool Authorized, ActionOrigin Origin)> AuthorizeActionOrUiAsync(HttpContext context)
    {
        if (IsLoopbackRequest(context))
        {
            return (true, ActionOrigin.StreamDeckPress);
        }

        var token = ExtractBearerToken(context.Request.Headers.Authorization);
        if (string.IsNullOrWhiteSpace(token) ||
            _pairingService is null ||
            !_pairingService.ValidateToken(token))
        {
            context.Response.Headers.WWWAuthenticate = "Bearer";
            await WriteJsonAsync(
                context,
                StatusCodes.Status401Unauthorized,
                new ErrorResponse("Pairing required.")).ConfigureAwait(false);
            return (false, ActionOrigin.Unknown);
        }

        return (true, ActionOrigin.PairedLanTap);
    }

    private IPAddress? ResolveRemoteIp(HttpContext context)
    {
        var ip = RemoteIpResolver?.Invoke(context) ?? context.Connection.RemoteIpAddress;
        if (ip is not null && ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }
        return ip;
    }

    private bool IsLoopbackRequest(HttpContext context)
    {
        var remoteIp = ResolveRemoteIp(context);
        return remoteIp is not null && IPAddress.IsLoopback(remoteIp);
    }

    private static string? ExtractBearerToken(Microsoft.Extensions.Primitives.StringValues authorizationHeaders)
    {
        foreach (var header in authorizationHeaders)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                continue;
            }

            const string prefix = "Bearer ";
            if (header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                var token = header[prefix.Length..].Trim();
                if (!string.IsNullOrWhiteSpace(token))
                {
                    return token;
                }
            }
        }

        return null;
    }

    private static bool TryMatchTriggerActionRoute(string path, out string rawActionSegment)
    {
        const string prefix = "/api/actions/";
        const string suffix = "/trigger";

        if (path.Length > prefix.Length + suffix.Length &&
            path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
            path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            rawActionSegment = path[prefix.Length..^suffix.Length];
            return true;
        }

        if (string.Equals(path, "/api/actions//trigger", StringComparison.OrdinalIgnoreCase))
        {
            rawActionSegment = string.Empty;
            return true;
        }

        rawActionSegment = string.Empty;
        return false;
    }

    private static int MapActionStatusToHttp(ActionStatus status) => status switch
    {
        ActionStatus.Ok => StatusCodes.Status200OK,
        ActionStatus.HoldNotAllowed => StatusCodes.Status400BadRequest,
        ActionStatus.UnknownAction => StatusCodes.Status404NotFound,
        ActionStatus.RejectedOrigin => StatusCodes.Status403Forbidden,
        ActionStatus.MapInactive or ActionStatus.Filtered => StatusCodes.Status409Conflict,
        ActionStatus.RateLimited => StatusCodes.Status429TooManyRequests,
        ActionStatus.AuthFailed or ActionStatus.Disconnected => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status502BadGateway
    };

    private async Task WriteMethodNotAllowedAsync(HttpContext context, string allowHeader, string message)
    {
        context.Response.Headers.Allow = allowHeader;
        await WriteJsonAsync(
            context,
            StatusCodes.Status405MethodNotAllowed,
            new ErrorResponse(message)).ConfigureAwait(false);
    }

    private async Task WriteJsonAsync<T>(HttpContext context, int statusCode, T payload, bool isHead = false)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        if (!isHead)
        {
            var bytes = SerializeSanitizedJsonBytes(payload);
            await context.Response.Body.WriteAsync(bytes, context.RequestAborted).ConfigureAwait(false);
        }
    }

    private byte[] SerializeSanitizedJsonBytes<T>(T payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        if (_sanitizer is not null)
        {
            json = _sanitizer(json);
        }
        return Encoding.UTF8.GetBytes(json);
    }

    private static async Task<(BodyReadStatus Status, T? Value)> ReadJsonBodyAsync<T>(HttpContext context)
    {
        if (context.Request.ContentLength is > MaxJsonBodyBytes)
        {
            return (BodyReadStatus.TooLarge, default);
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[1024];
        var total = 0;

        while (true)
        {
            var read = await context.Request.Body
                .ReadAsync(chunk.AsMemory(0, chunk.Length), context.RequestAborted)
                .ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            total += read;
            if (total > MaxJsonBodyBytes)
            {
                return (BodyReadStatus.TooLarge, default);
            }

            buffer.Write(chunk, 0, read);
        }

        if (total == 0)
        {
            return (BodyReadStatus.Empty, default);
        }

        return ParseJsonBody<T>(buffer.GetBuffer(), total);
    }

    private static (BodyReadStatus Status, T? Value) ParseJsonBody<T>(byte[] buffer, int length)
    {
        var rawBytes = buffer.AsSpan(0, length);
        var hasNonWhitespace = false;
        foreach (var b in rawBytes)
        {
            if (b is not (byte)' ' and not (byte)'\t' and not (byte)'\r' and not (byte)'\n')
            {
                hasNonWhitespace = true;
                break;
            }
        }

        if (!hasNonWhitespace)
        {
            return (BodyReadStatus.Empty, default);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<T>(rawBytes, JsonReadOptions);
            return parsed is null
                ? (BodyReadStatus.InvalidJson, default)
                : (BodyReadStatus.Ok, parsed);
        }
        catch (JsonException)
        {
            return (BodyReadStatus.InvalidJson, default);
        }
    }

    private enum BodyReadStatus
    {
        Ok,
        Empty,
        InvalidJson,
        TooLarge
    }

    private sealed record PairRequest(string? Pin);
    private sealed record PairResponse(string Token);
    private sealed record TriggerActionRequest(long? HoldMs);
    private sealed record ActionTriggerResponse(bool Succeeded, string Status, string ActionName, string? Message = null);
    private sealed record ActionsCatalogResponse(
        IReadOnlyList<ActionDescriptor> Actions,
        IReadOnlyList<ActionCategoryGroup> Groups,
        IReadOnlyList<SdkFieldDefinition> Fields,
        string? RefreshError,
        DateTimeOffset ServerTimeUtc);
    private sealed record PresetsCatalogResponse(
        IReadOnlyList<LayoutPreset> SuggestedPresets,
        IReadOnlyList<LayoutPreset> UserPresets,
        string? ActivePresetId,
        bool AutoRoleSwitchEnabled);
    private sealed record UiPageResponse(bool Ok, string? Tab, string? PresetId);
    private sealed record ErrorResponse(string Error, int? RetryAfterSeconds = null);

    private async Task HandleSseAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "text/event-stream; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers["X-Accel-Buffering"] = "no";

        var channel = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

        lock (_subscribersLock)
        {
            _subscribers.Add(channel);
        }

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            context.RequestAborted,
            _shutdownCts?.Token ?? CancellationToken.None);
        var ct = linkedCts.Token;

        var minInterval = TimeSpan.FromMilliseconds(1000.0 / _options.MaxSseHz);

        try
        {
            var initialBytes = SerializeSanitizedJsonBytes(_stateProvider());
            await WriteSseEventAsync(context.Response, initialBytes, ct).ConfigureAwait(false);
            var lastSent = DateTime.UtcNow;

            while (!ct.IsCancellationRequested)
            {
                var hasItem = await channel.Reader.WaitToReadAsync(ct).ConfigureAwait(false);
                if (!hasItem)
                {
                    break;
                }

                byte[]? latest = null;
                while (channel.Reader.TryRead(out var item))
                {
                    latest = item;
                }

                if (latest is null)
                {
                    continue;
                }

                var elapsed = DateTime.UtcNow - lastSent;
                if (elapsed < minInterval)
                {
                    await Task.Delay(minInterval - elapsed, ct).ConfigureAwait(false);
                    while (channel.Reader.TryRead(out var newer))
                    {
                        latest = newer;
                    }
                }

                await WriteSseEventAsync(context.Response, latest, ct).ConfigureAwait(false);
                lastSent = DateTime.UtcNow;
            }
        }
        catch (OperationCanceledException)
        {
            // Normal client disconnect or server shutdown.
        }
        finally
        {
            lock (_subscribersLock)
            {
                _subscribers.Remove(channel);
            }
            channel.Writer.TryComplete();
        }
    }

    private static async Task WriteSseEventAsync(HttpResponse response, byte[] jsonBytes, CancellationToken ct)
    {
        await response.Body.WriteAsync(SsePrefix, ct).ConfigureAwait(false);
        await response.Body.WriteAsync(jsonBytes, ct).ConfigureAwait(false);
        await response.Body.WriteAsync(SseSuffix, ct).ConfigureAwait(false);
        await response.Body.FlushAsync(ct).ConfigureAwait(false);
    }

    private async Task HandleStaticFileAsync(HttpContext context, string requestPath, bool isHead)
    {
        var relative = requestPath.TrimStart('/');
        if (string.IsNullOrEmpty(relative))
        {
            relative = "index.html";
        }

        var rootFull = Path.GetFullPath(_options.WwwRootPath);
        var rootWithSep = rootFull.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        var candidateFull = Path.GetFullPath(Path.Combine(rootFull, relative.Replace('/', Path.DirectorySeparatorChar)));

        if (!candidateFull.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (!File.Exists(candidateFull))
        {
            if (string.Equals(relative, "index.html", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "text/html; charset=utf-8";
                if (!isHead)
                {
                    await context.Response.WriteAsync(FallbackHtml, context.RequestAborted).ConfigureAwait(false);
                }
                return;
            }

            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var ext = Path.GetExtension(candidateFull);
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.Headers.CacheControl = "no-store";
        context.Response.ContentType = MimeTypes.TryGetValue(ext, out var mime)
            ? mime
            : "application/octet-stream";

        if (!isHead)
        {
            await context.Response.SendFileAsync(candidateFull, context.RequestAborted).ConfigureAwait(false);
        }
    }

    private static bool IsAddressInUse(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is SocketException sock && sock.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsLanBindUnavailable(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is SocketException sock &&
                sock.SocketErrorCode is SocketError.AddressNotAvailable or SocketError.AccessDenied or SocketError.NetworkDown or SocketError.NetworkUnreachable)
            {
                return true;
            }
        }
        return false;
    }
}
