using System.Threading.Channels;
using C5CNet.Core.Config;
using Grpc.Core;
using Grpc.Net.Client;
using Sc.Game.Telemetry.V1;

namespace C5CNet.Core.Telemetry;

/// <summary>
/// Configuration options for <see cref="TelemetryClient"/>.
/// </summary>
public sealed record TelemetryClientOptions
{
    public const int DefaultChannelCapacity = 32;
    public static readonly TimeSpan DefaultKeepAlivePingDelay = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan DefaultKeepAlivePingTimeout = TimeSpan.FromSeconds(5);

    public string Host { get; init; } = AppSettings.DefaultHost;
    public int Port { get; init; } = AppSettings.DefaultPort;
    public bool AllowNonLoopback { get; init; }
    public int ChannelCapacity { get; init; } = DefaultChannelCapacity;
    public TimeSpan KeepAlivePingDelay { get; init; } = DefaultKeepAlivePingDelay;
    public TimeSpan KeepAlivePingTimeout { get; init; } = DefaultKeepAlivePingTimeout;
}

/// <summary>
/// Streams <c>sc.game.telemetry.v1</c> frames over loopback gRPC, attaches
/// <c>authorization: Bearer &lt;passphrase&gt;</c> metadata on every call, drives
/// <see cref="ConnectionStateMachine"/>, maintains <see cref="TrackedContractCache"/>,
/// and publishes normalized <see cref="TelemetryFrame"/>s to a drop-oldest bounded channel.
/// </summary>
public sealed class TelemetryClient : IAsyncDisposable
{
    private readonly IPassphraseStore _passphraseStore;
    private readonly TelemetryClientOptions _options;
    private readonly ConnectionStateMachine _stateMachine;
    private readonly TrackedContractCache _contractCache;
    private readonly TimeProvider _timeProvider;
    private readonly Channel<TelemetryFrame> _frameChannel;
    private readonly SocketsHttpHandler _httpHandler;
    private readonly GrpcChannel _grpcChannel;
    private readonly GameTelemetryService.GameTelemetryServiceClient _grpcClient;
    private readonly object _gate = new();

    private CancellationTokenSource? _runCts;
    private CancellationTokenSource? _attemptCts;
    private Task? _runTask;
    private TaskCompletionSource<bool> _authWakeTcs = CreateWakeTcs();
    private long _passphraseVersion;
    private TelemetryFrame? _latestFrame;
    private string? _lastError;
    private bool _disposed;

    public TelemetryClient(
        IPassphraseStore passphraseStore,
        TelemetryClientOptions? options = null,
        ConnectionStateMachine? stateMachine = null,
        TrackedContractCache? contractCache = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(passphraseStore);

        _options = options ?? new TelemetryClientOptions();
        if (_options.ChannelCapacity < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                _options.ChannelCapacity,
                "Channel capacity must be at least 1.");
        }

        if (_options.KeepAlivePingDelay <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                _options.KeepAlivePingDelay,
                "KeepAlivePingDelay must be positive.");
        }

        if (_options.KeepAlivePingTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                _options.KeepAlivePingTimeout,
                "KeepAlivePingTimeout must be positive.");
        }

        EndpointUri = LoopbackGuard.BuildGrpcUri(_options.Host, _options.Port, _options.AllowNonLoopback);

        _passphraseStore = passphraseStore;
        _stateMachine = stateMachine ?? new ConnectionStateMachine();
        _contractCache = contractCache ?? new TrackedContractCache();
        _timeProvider = timeProvider ?? TimeProvider.System;

        _frameChannel = Channel.CreateBounded<TelemetryFrame>(new BoundedChannelOptions(_options.ChannelCapacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleWriter = true,
            SingleReader = false
        });

        _httpHandler = CreateHttpHandler(_options);
        _grpcChannel = GrpcChannel.ForAddress(EndpointUri, new GrpcChannelOptions
        {
            HttpHandler = _httpHandler,
            DisposeHttpClient = false
        });
        _grpcClient = new GameTelemetryService.GameTelemetryServiceClient(_grpcChannel);
    }

    public Uri EndpointUri { get; }
    public ChannelReader<TelemetryFrame> Frames => _frameChannel.Reader;
    public ConnectionState State => _stateMachine.CurrentState;
    public TelemetryFrame? LatestFrame => Volatile.Read(ref _latestFrame);
    public string? LastError => Volatile.Read(ref _lastError);
    public TimeSpan KeepAlivePingDelay => _options.KeepAlivePingDelay;
    internal GameTelemetryService.GameTelemetryServiceClient GrpcClient => _grpcClient;

    public event EventHandler<ConnectionState>? StateChanged;

    public static SocketsHttpHandler CreateHttpHandler(TelemetryClientOptions? options = null)
    {
        var opts = options ?? new TelemetryClientOptions();
        return new SocketsHttpHandler
        {
            UseProxy = false,
            EnableMultipleHttp2Connections = true,
            KeepAlivePingDelay = opts.KeepAlivePingDelay,
            KeepAlivePingTimeout = opts.KeepAlivePingTimeout,
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.Always
        };
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_runTask is { IsCompleted: false })
            {
                return Task.CompletedTask;
            }

            _runCts?.Dispose();
            _runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _runTask = Task.Run(() => RunLoopAsync(_runCts.Token), CancellationToken.None);
        }

        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        Task? runTask;
        ConnectionState? newState = null;

        lock (_gate)
        {
            runTask = _runTask;
            _runCts?.Cancel();
            _attemptCts?.Cancel();
            WakeAuthWaitersLocked();
        }

        if (runTask is not null)
        {
            try
            {
                await runTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Expected on shutdown.
            }
        }

        lock (_gate)
        {
            _contractCache.Reset();
            var prev = _stateMachine.CurrentState;
            var transition = _stateMachine.Disconnect();
            if (transition.State != prev)
            {
                newState = transition.State;
            }

            _attemptCts?.Dispose();
            _attemptCts = null;
            _runCts?.Dispose();
            _runCts = null;
            _runTask = null;
        }

        if (newState is not null)
        {
            RaiseStateChanged(newState.Value);
        }
    }

    /// <summary>
    /// Signals that the user updated or replaced the stored passphrase.
    /// Resumes retries if currently parked in <see cref="ConnectionState.AuthFailed"/>,
    /// or interrupts backoff/active stream to reconnect with the new credential.
    /// </summary>
    public void NotifyPassphraseUpdated()
    {
        ConnectionState? newState = null;

        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _passphraseVersion++;
            var prev = _stateMachine.CurrentState;
            var transition = _stateMachine.PassphraseUpdated();
            if (transition.State != prev)
            {
                newState = transition.State;
            }

            WakeAuthWaitersLocked();
            _attemptCts?.Cancel();
        }

        if (newState is not null)
        {
            RaiseStateChanged(newState.Value);
        }
    }

    internal Metadata? TryCreateAuthMetadata()
    {
        var raw = _passphraseStore.Load();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var trimmed = raw.Trim();
        return new Metadata
        {
            { "authorization", $"Bearer {trimmed}" }
        };
    }

    internal void NotifyExternalAuthFailure()
    {
        ConnectionState? newState = null;

        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _contractCache.Reset();
            var prev = _stateMachine.CurrentState;
            var transition = _stateMachine.HandleFailure(ConnectionFailureKind.Unauthenticated);
            if (transition.State != prev)
            {
                newState = transition.State;
            }

            _attemptCts?.Cancel();
        }

        if (newState is not null)
        {
            RaiseStateChanged(newState.Value);
        }
    }

    public async ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }

        await StopAsync().ConfigureAwait(false);
        _frameChannel.Writer.TryComplete();
        _grpcChannel.Dispose();
        _httpHandler.Dispose();
    }

    public override string ToString()
        => $"TelemetryClient(Endpoint={EndpointUri}, State={State})";

    private async Task RunLoopAsync(CancellationToken runToken)
    {
        while (!runToken.IsCancellationRequested)
        {
            CancellationTokenSource attemptCts;
            long attemptPassphraseVersion;
            ConnectionState? connectingState = null;

            lock (_gate)
            {
                if (runToken.IsCancellationRequested)
                {
                    break;
                }

                _attemptCts?.Dispose();
                _attemptCts = CancellationTokenSource.CreateLinkedTokenSource(runToken);
                attemptCts = _attemptCts;
                attemptPassphraseVersion = _passphraseVersion;

                var prev = _stateMachine.CurrentState;
                var transition = _stateMachine.StartConnecting();
                if (transition.State != prev)
                {
                    connectingState = transition.State;
                }
            }

            if (connectingState is not null)
            {
                RaiseStateChanged(connectingState.Value);
            }

            Metadata? headers;
            try
            {
                headers = TryCreateAuthMetadata();
            }
            catch (Exception ex) when (!runToken.IsCancellationRequested)
            {
                Volatile.Write(ref _lastError, $"{ex.GetType().Name}: Failed to read stored passphrase.");
                headers = null;
            }

            if (headers is null)
            {
                var delay = HandleFailureAndResetCache(
                    ConnectionFailureKind.Unavailable,
                    attemptPassphraseVersion,
                    out var parkedForAuth,
                    out _);

                if (!parkedForAuth && delay > TimeSpan.Zero)
                {
                    await WaitDelayAsync(delay, attemptCts.Token, runToken).ConfigureAwait(false);
                }

                continue;
            }

            var receivedAnyFrame = false;
            try
            {
                using var call = _grpcClient.TelemetryStream(
                    new TelemetryStreamRequest(),
                    headers,
                    cancellationToken: attemptCts.Token);

                while (await call.ResponseStream.MoveNext(attemptCts.Token).ConfigureAwait(false))
                {
                    if (!receivedAnyFrame)
                    {
                        receivedAnyFrame = true;
                        Volatile.Write(ref _lastError, null);
                        MarkConnectedAndNotify();
                    }

                    var frame = TelemetryFrameMapper.Map(
                        call.ResponseStream.Current,
                        _timeProvider.GetUtcNow(),
                        _contractCache);

                    Volatile.Write(ref _latestFrame, frame);
                    _frameChannel.Writer.TryWrite(frame);
                }

                // Server ended stream cleanly -> treat as dropped stream and reconnect with backoff.
                Volatile.Write(ref _lastError, "StreamEnded");
                var dropDelay = HandleFailureAndResetCache(
                    ConnectionFailureKind.StreamDropped,
                    attemptPassphraseVersion,
                    out _,
                    out _);

                if (dropDelay > TimeSpan.Zero)
                {
                    await WaitDelayAsync(dropDelay, attemptCts.Token, runToken).ConfigureAwait(false);
                }
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled && attemptCts.IsCancellationRequested)
            {
                _contractCache.Reset();
            }
            catch (OperationCanceledException) when (attemptCts.IsCancellationRequested)
            {
                _contractCache.Reset();
            }
            catch (RpcException ex)
            {
                var inner = ex.Status.DebugException?.InnerException?.Message ?? ex.Status.DebugException?.Message;
                Volatile.Write(ref _lastError, inner is null ? $"{ex.StatusCode}: {ex.Status.Detail}" : $"{ex.StatusCode}: {ex.Status.Detail} ({inner})");
                var failureKind = ex.StatusCode switch
                {
                    StatusCode.Unauthenticated => ConnectionFailureKind.Unauthenticated,
                    StatusCode.ResourceExhausted => ConnectionFailureKind.ResourceExhausted,
                    _ => receivedAnyFrame
                        ? ConnectionFailureKind.StreamDropped
                        : ConnectionFailureKind.Unavailable
                };

                var delay = HandleFailureAndResetCache(
                    failureKind,
                    attemptPassphraseVersion,
                    out var parkedForAuth,
                    out var authWakeTask);

                if (parkedForAuth && authWakeTask is not null)
                {
                    try
                    {
                        await authWakeTask.WaitAsync(runToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (runToken.IsCancellationRequested)
                    {
                        break;
                    }
                }
                else if (delay > TimeSpan.Zero)
                {
                    await WaitDelayAsync(delay, attemptCts.Token, runToken).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (!runToken.IsCancellationRequested)
            {
                Volatile.Write(ref _lastError, $"{ex.GetType().Name}: {ex.Message}");
                var delay = HandleFailureAndResetCache(
                    ConnectionFailureKind.Unavailable,
                    attemptPassphraseVersion,
                    out _,
                    out _);

                if (delay > TimeSpan.Zero)
                {
                    await WaitDelayAsync(delay, attemptCts.Token, runToken).ConfigureAwait(false);
                }
            }
        }
    }

    private void MarkConnectedAndNotify()
    {
        ConnectionState? newState = null;

        lock (_gate)
        {
            var prev = _stateMachine.CurrentState;
            var transition = _stateMachine.MarkConnected();
            if (transition.State != prev)
            {
                newState = transition.State;
            }
        }

        if (newState is not null)
        {
            RaiseStateChanged(newState.Value);
        }
    }

    private TimeSpan HandleFailureAndResetCache(
        ConnectionFailureKind failureKind,
        long attemptPassphraseVersion,
        out bool parkedForAuth,
        out Task? authWakeTask)
    {
        ConnectionState? newState = null;
        TimeSpan delay;
        parkedForAuth = false;
        authWakeTask = null;

        lock (_gate)
        {
            _contractCache.Reset();

            // If the passphrase changed while this attempt was already in flight,
            // do not enter AuthFailed or sleep; immediately retry with the new passphrase.
            if (_passphraseVersion != attemptPassphraseVersion)
            {
                return TimeSpan.Zero;
            }

            var prev = _stateMachine.CurrentState;
            var transition = _stateMachine.HandleFailure(failureKind);
            if (transition.State != prev)
            {
                newState = transition.State;
            }

            if (!transition.ShouldRetry && transition.State == ConnectionState.AuthFailed)
            {
                parkedForAuth = true;
                authWakeTask = _authWakeTcs.Task;
                delay = TimeSpan.Zero;
            }
            else
            {
                delay = transition.RetryDelay;
            }
        }

        if (newState is not null)
        {
            RaiseStateChanged(newState.Value);
        }

        return delay;
    }

    private async Task WaitDelayAsync(TimeSpan delay, CancellationToken attemptToken, CancellationToken runToken)
    {
        try
        {
            await Task.Delay(delay, _timeProvider, attemptToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!runToken.IsCancellationRequested)
        {
            // Woken early by NotifyPassphraseUpdated().
        }
    }

    private void WakeAuthWaitersLocked()
    {
        var previous = _authWakeTcs;
        _authWakeTcs = CreateWakeTcs();
        previous.TrySetResult(true);
    }

    private void RaiseStateChanged(ConnectionState state)
        => StateChanged?.Invoke(this, state);

    private static TaskCompletionSource<bool> CreateWakeTcs()
        => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
