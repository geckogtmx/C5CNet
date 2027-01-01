namespace C5CNet.Core.Telemetry;

/// <summary>
/// Pure, deterministic connection state machine and reconnect backoff calculator.
/// Contains no gRPC dependencies and performs no sleeping or I/O.
/// </summary>
public sealed class ConnectionStateMachine
{
    public static readonly TimeSpan DefaultInitialBackoff = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan DefaultMaxBackoff = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan DefaultResourceExhaustedMinDelay = TimeSpan.FromMilliseconds(1500);

    private readonly object _gate = new();
    private readonly TimeSpan _initialBackoff;
    private readonly TimeSpan _maxBackoff;
    private readonly TimeSpan _resourceExhaustedMinDelay;

    public ConnectionStateMachine(
        TimeSpan? initialBackoff = null,
        TimeSpan? maxBackoff = null,
        TimeSpan? resourceExhaustedMinDelay = null)
    {
        _initialBackoff = initialBackoff ?? DefaultInitialBackoff;
        _maxBackoff = maxBackoff ?? DefaultMaxBackoff;
        _resourceExhaustedMinDelay = resourceExhaustedMinDelay ?? DefaultResourceExhaustedMinDelay;

        if (_initialBackoff <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(initialBackoff), "Initial backoff must be positive.");
        }

        if (_maxBackoff < _initialBackoff)
        {
            throw new ArgumentOutOfRangeException(nameof(maxBackoff), "Max backoff must be >= initial backoff.");
        }

        if (_resourceExhaustedMinDelay < DefaultResourceExhaustedMinDelay)
        {
            throw new ArgumentOutOfRangeException(
                nameof(resourceExhaustedMinDelay),
                "ResourceExhausted delay must be >= 1.5s.");
        }
    }

    public ConnectionState CurrentState
    {
        get
        {
            lock (_gate)
            {
                return _currentState;
            }
        }
    }

    public int ConsecutiveBackoffAttempts
    {
        get
        {
            lock (_gate)
            {
                return _consecutiveBackoffAttempts;
            }
        }
    }

    private ConnectionState _currentState = ConnectionState.Disconnected;
    private int _consecutiveBackoffAttempts;

    public ConnectionTransition StartConnecting()
    {
        lock (_gate)
        {
            _currentState = ConnectionState.Connecting;
            return new ConnectionTransition(_currentState, ShouldRetry: false, RetryDelay: TimeSpan.Zero);
        }
    }

    public ConnectionTransition MarkConnected()
    {
        lock (_gate)
        {
            _currentState = ConnectionState.ConnectedLive;
            _consecutiveBackoffAttempts = 0;
            return new ConnectionTransition(_currentState, ShouldRetry: false, RetryDelay: TimeSpan.Zero);
        }
    }

    public ConnectionTransition HandleFailure(ConnectionFailureKind failure)
    {
        lock (_gate)
        {
            switch (failure)
            {
                case ConnectionFailureKind.Unauthenticated:
                    _currentState = ConnectionState.AuthFailed;
                    _consecutiveBackoffAttempts = 0;
                    return new ConnectionTransition(_currentState, ShouldRetry: false, RetryDelay: TimeSpan.Zero);

                case ConnectionFailureKind.ResourceExhausted:
                {
                    var delay = ComputeExponentialBackoffLocked();
                    if (delay < _resourceExhaustedMinDelay)
                    {
                        delay = _resourceExhaustedMinDelay;
                    }

                    _consecutiveBackoffAttempts++;
                    _currentState = ConnectionState.BackoffReconnecting;
                    return new ConnectionTransition(_currentState, ShouldRetry: true, RetryDelay: delay);
                }

                case ConnectionFailureKind.Unavailable:
                case ConnectionFailureKind.StreamDropped:
                {
                    var delay = ComputeExponentialBackoffLocked();
                    _consecutiveBackoffAttempts++;
                    _currentState = ConnectionState.BackoffReconnecting;
                    return new ConnectionTransition(_currentState, ShouldRetry: true, RetryDelay: delay);
                }

                default:
                    throw new ArgumentOutOfRangeException(nameof(failure), failure, null);
            }
        }
    }

    public ConnectionTransition PassphraseUpdated()
    {
        lock (_gate)
        {
            var wasAuthFailed = _currentState == ConnectionState.AuthFailed;
            _consecutiveBackoffAttempts = 0;
            _currentState = ConnectionState.Disconnected;
            return new ConnectionTransition(_currentState, ShouldRetry: wasAuthFailed, RetryDelay: TimeSpan.Zero);
        }
    }

    public ConnectionTransition Disconnect()
    {
        lock (_gate)
        {
            _consecutiveBackoffAttempts = 0;
            _currentState = ConnectionState.Disconnected;
            return new ConnectionTransition(_currentState, ShouldRetry: false, RetryDelay: TimeSpan.Zero);
        }
    }

    private TimeSpan ComputeExponentialBackoffLocked()
    {
        var exponent = Math.Min(_consecutiveBackoffAttempts, 10);
        var multiplier = 1 << exponent;
        var rawMs = _initialBackoff.TotalMilliseconds * multiplier;
        var cappedMs = Math.Min(rawMs, _maxBackoff.TotalMilliseconds);
        return TimeSpan.FromMilliseconds(cappedMs);
    }
}
