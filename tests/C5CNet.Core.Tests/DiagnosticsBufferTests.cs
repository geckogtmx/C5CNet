using C5CNet.Core.Diagnostics;
using C5CNet.Core.Telemetry;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class DiagnosticsBufferTests
{
    [Fact]
    public void AddAndGetSnapshot_EvictsEntriesOlderThan120Seconds()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var buffer = new DiagnosticsBuffer(timeProvider: clock);

        buffer.Add(new DiagnosticsSample(clock.GetUtcNow(), 60f, 30f, 25f, 1500, 6000));

        clock.Advance(TimeSpan.FromSeconds(60));
        buffer.Add(new DiagnosticsSample(clock.GetUtcNow(), 55f, 28f, 30f, 1600, 6200));

        // At t=+121s, the t=0 sample is older than 120s and must be evicted; t=60s remains.
        clock.Advance(TimeSpan.FromSeconds(61));
        var snapshot = buffer.GetSnapshot();

        Assert.Single(snapshot);
        Assert.Equal(55f, snapshot[0].ClientFps);
        Assert.Equal(1, buffer.Count);
    }

    [Fact]
    public void RecordAndGetSummary_ComputesRollingStats_AndHandlesEmptyWindow()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var buffer = new DiagnosticsBuffer(timeProvider: clock);

        buffer.Record(new DiagnosticsDto(60f, 16.6f, 30f, 20f, 0f, 8000, 7000, 12000, "us-east-01"));
        clock.Advance(TimeSpan.FromSeconds(10));
        buffer.Record(new DiagnosticsDto(40f, 25.0f, 20f, 40f, 0f, 16000, 7200, 12000, "us-east-01"));

        var summary = buffer.GetSummary();
        Assert.Equal(2, summary.SampleCount);
        Assert.Equal(50f, summary.AvgClientFps);
        Assert.Equal(40f, summary.MinClientFps);
        Assert.Equal(25f, summary.AvgServerFps);
        Assert.Equal(30f, summary.AvgPingMs);
        Assert.Equal(2000u, summary.LatestRxBytesPerSec);
        Assert.Equal(7200u, summary.LatestVramUsedMb);

        clock.Advance(TimeSpan.FromSeconds(121));
        var emptySummary = buffer.GetSummary();
        Assert.Equal(0, emptySummary.SampleCount);
        Assert.Null(emptySummary.AvgClientFps);
    }

    private sealed class MutableTimeProvider(DateTimeOffset initialUtc) : TimeProvider
    {
        private DateTimeOffset _utcNow = initialUtc;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow += delta;
    }
}
