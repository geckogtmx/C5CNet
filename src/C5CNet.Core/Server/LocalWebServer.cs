using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using C5CNet.Core.Config;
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
    DateTimeOffset ServerTimeUtc);

/// <summary>
/// Read-only local HTTP + SSE server for Monitor 2 and optional private-LAN tablet display.
/// </summary>
public sealed class LocalWebServer : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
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
    private readonly object _subscribersLock = new();
    private readonly List<Channel<byte[]>> _subscribers = [];

    private IWebHost? _host;
    private CancellationTokenSource? _shutdownCts;

    public LocalWebServer(
        LocalWebServerOptions options,
        Func<LocalServerStateDto> stateProvider,
        Func<string, string>? sanitizer = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _stateProvider = stateProvider ?? throw new ArgumentNullException(nameof(stateProvider));
        _sanitizer = sanitizer;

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

        var host = new WebHostBuilder()
            .UseKestrel(kestrel =>
            {
                kestrel.Listen(IPAddress.Loopback, _options.Port);
                if (lanIp is not null)
                {
                    kestrel.Listen(lanIp, _options.Port);
                }
            })
            .Configure(app => app.Run(HandleRequestAsync))
            .Build();

        _shutdownCts = new CancellationTokenSource();

        try
        {
            await host.StartAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsAddressInUse(ex))
        {
            host.Dispose();
            _shutdownCts.Dispose();
            _shutdownCts = null;

            IsListening = false;
            BoundPort = 0;
            BoundUrls = Array.Empty<string>();
            LastWarning = $"Port {_options.Port} is already in use. Local web server is disabled.";

            return new LocalWebServerStartResult(false, 0, BoundUrls, LastWarning);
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
        LastWarning = null;

        return new LocalWebServerStartResult(true, BoundPort, BoundUrls, null);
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

        var payload = SerializeStateBytes(_stateProvider());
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
        if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method))
        {
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            context.Response.Headers.Allow = "GET, HEAD";
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsync(
                "{\"error\":\"Method not allowed. This server is read-only.\"}",
                context.RequestAborted).ConfigureAwait(false);
            return;
        }

        var path = context.Request.Path.Value ?? "/";

        if (string.Equals(path, "/api/state", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Headers.CacheControl = "no-store";
            if (!HttpMethods.IsHead(method))
            {
                var bytes = SerializeStateBytes(_stateProvider());
                await context.Response.Body.WriteAsync(bytes, context.RequestAborted).ConfigureAwait(false);
            }
            return;
        }

        if (string.Equals(path, "/api/stream", StringComparison.OrdinalIgnoreCase))
        {
            await HandleSseAsync(context).ConfigureAwait(false);
            return;
        }

        await HandleStaticFileAsync(context, path, HttpMethods.IsHead(method)).ConfigureAwait(false);
    }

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
            var initialBytes = SerializeStateBytes(_stateProvider());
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

    private byte[] SerializeStateBytes(LocalServerStateDto state)
    {
        var json = JsonSerializer.Serialize(state, JsonOptions);
        if (_sanitizer is not null)
        {
            json = _sanitizer(json);
        }
        return Encoding.UTF8.GetBytes(json);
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
}
