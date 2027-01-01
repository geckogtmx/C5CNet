using C5CNet.Core.Telemetry;

namespace C5CNet.Core.Diagnostics;

public sealed record DiagnosticsSample(
    DateTimeOffset TimestampUtc,
    float ClientFps,
    float? ServerFps,
    float? PingMs,
    uint? RxBytesPerSec,
    uint? VramUsedMb);

public sealed record DiagnosticsSummary(
    int SampleCount,
    double WindowSeconds,
    float? AvgClientFps,
    float? MinClientFps,
    float? AvgServerFps,
    float? AvgPingMs,
    uint? LatestRxBytesPerSec,
    uint? LatestVramUsedMb);

/// <summary>
/// Thread-safe rolling diagnostics ring buffer (<c>DIAG-01</c>) holding up to 120 seconds of samples.
/// </summary>
public sealed class DiagnosticsBuffer
{
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromSeconds(120);

    private readonly object _gate = new();
    private readonly Queue<DiagnosticsSample> _samples = new();
    private readonly TimeSpan _window;
    private readonly TimeProvider _timeProvider;

    public DiagnosticsBuffer(TimeSpan? window = null, TimeProvider? timeProvider = null)
    {
        var resolvedWindow = window ?? DefaultWindow;
        if (resolvedWindow <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(window), "Window must be positive.");
        }

        _window = resolvedWindow;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public int Count
    {
        get
        {
            lock (_gate)
            {
                EvictExpiredLocked(_timeProvider.GetUtcNow());
                return _samples.Count;
            }
        }
    }

    public void Add(DiagnosticsSample sample)
    {
        ArgumentNullException.ThrowIfNull(sample);

        lock (_gate)
        {
            _samples.Enqueue(sample);
            EvictExpiredLocked(_timeProvider.GetUtcNow());
        }
    }

    public void Record(DiagnosticsDto diagnostics, DateTimeOffset? timestampUtc = null)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);

        Add(new DiagnosticsSample(
            TimestampUtc: timestampUtc ?? _timeProvider.GetUtcNow(),
            ClientFps: diagnostics.ClientFps,
            ServerFps: diagnostics.ServerFps,
            PingMs: diagnostics.PingMs,
            RxBytesPerSec: diagnostics.BitsPerSecondIn is uint bps ? bps / 8u : null,
            VramUsedMb: diagnostics.VramUsedMb));
    }

    public IReadOnlyList<DiagnosticsSample> GetSnapshot()
    {
        lock (_gate)
        {
            EvictExpiredLocked(_timeProvider.GetUtcNow());
            return _samples.ToArray();
        }
    }

    public DiagnosticsSummary GetSummary()
    {
        lock (_gate)
        {
            EvictExpiredLocked(_timeProvider.GetUtcNow());
            if (_samples.Count == 0)
            {
                return new DiagnosticsSummary(0, _window.TotalSeconds, null, null, null, null, null, null);
            }

            var items = _samples.ToArray();
            var avgClientFps = items.Average(s => s.ClientFps);
            var minClientFps = items.Min(s => s.ClientFps);
            var serverFps = items.Where(s => s.ServerFps.HasValue).Select(s => s.ServerFps!.Value).ToArray();
            var pings = items.Where(s => s.PingMs.HasValue).Select(s => s.PingMs!.Value).ToArray();
            var latest = items[^1];

            return new DiagnosticsSummary(
                SampleCount: items.Length,
                WindowSeconds: _window.TotalSeconds,
                AvgClientFps: avgClientFps,
                MinClientFps: minClientFps,
                AvgServerFps: serverFps.Length > 0 ? serverFps.Average() : null,
                AvgPingMs: pings.Length > 0 ? pings.Average() : null,
                LatestRxBytesPerSec: latest.RxBytesPerSec,
                LatestVramUsedMb: latest.VramUsedMb);
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _samples.Clear();
        }
    }

    private void EvictExpiredLocked(DateTimeOffset nowUtc)
    {
        var cutoff = nowUtc - _window;
        while (_samples.Count > 0 && _samples.Peek().TimestampUtc < cutoff)
        {
            _samples.Dequeue();
        }
    }
}
