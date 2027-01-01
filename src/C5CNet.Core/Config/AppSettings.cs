namespace C5CNet.Core.Config;

/// <summary>
/// Persisted window placement bounds in device pixels.
/// </summary>
public sealed record WindowBounds(int X, int Y, int Width, int Height);

/// <summary>
/// Non-secret local application settings persisted as JSON (<c>ADR-004</c>).
/// Never contains the Star Citizen telemetry passphrase.
/// </summary>
public sealed record AppSettings
{
    public const string DefaultHost = "127.0.0.1";
    public const int DefaultPort = 2942;
    public const int DefaultLanPort = 8080;

    public string Host { get; init; } = DefaultHost;
    public int Port { get; init; } = DefaultPort;
    public int LanPort { get; init; } = DefaultLanPort;
    public bool LanEnabled { get; init; }
    public WindowBounds? WindowBounds { get; init; }
    public bool AutoRoleSwitchEnabled { get; init; } = true;
    public string? ActivePresetId { get; init; }
}
