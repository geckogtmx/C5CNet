namespace C5CNet.Core.Telemetry;

public enum ConnectionState
{
    Disconnected,
    Connecting,
    ConnectedLive,
    AuthFailed,
    BackoffReconnecting
}

public enum ConnectionFailureKind
{
    Unavailable,
    Unauthenticated,
    ResourceExhausted,
    StreamDropped
}

public sealed record ConnectionTransition(
    ConnectionState State,
    bool ShouldRetry,
    TimeSpan RetryDelay);
