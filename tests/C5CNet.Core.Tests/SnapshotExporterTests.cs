using System.Text.Json;
using C5CNet.Core.Diagnostics;
using C5CNet.Core.Telemetry;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class SnapshotExporterTests : IDisposable
{
    private readonly string _tempDir;

    public SnapshotExporterTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"c5cnet-snapshots-{Guid.NewGuid():N}");
    }

    [Fact]
    public void Export_WritesValidSnapshotFile_AndRedactsPassphraseAndUserPaths()
    {
        const string sentinelPassphrase = "super-secret-sc-passphrase";
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var fixedClock = new FixedTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 15, 30, TimeSpan.Zero));
        var exporter = new SnapshotExporter(_tempDir, fixedClock);

        var frame = new TelemetryFrame
        {
            ReceivedAtUtc = fixedClock.GetUtcNow(),
            Sequence = 101,
            Flight = new FlightDto(
                ShipName: $"Echo {sentinelPassphrase} Ship",
                ClassName: "ANVL_Arrow",
                Manufacturer: "Anvil",
                VehicleType: "Spaceship",
                LightsEnabled: true,
                HullHealth: 1.0f,
                ShieldLevel: 1.0f,
                ShieldFaces: null,
                MasterMode: "SCM",
                MasterModeSpooled: true,
                DoorOpenState: null,
                DoorLockState: null,
                IsLanded: false,
                GearState: "Retracted",
                VtolState: null,
                SpeedMps: 200f,
                AltitudeM: 1000f,
                RadarAltitudeM: 500f,
                VerticalSpeedMps: 0f,
                HeadingDeg: 90f,
                HydrogenFuel: 0.9f,
                QuantumFuel: 0.8f,
                GMeter: null,
                BoostEngaged: false,
                BoostReserves: 1.0f,
                BoostCritical: false,
                Coupled: null,
                CruiseMode: null,
                SpeedLimiter: null,
                GSafe: null,
                Esp: null,
                QuantumState: null,
                QuantumSpoolRatio: null,
                QuantumCalibrationRatio: null,
                QuantumDestination: $@"{userProfile}\AppData\Local\C5CNet",
                QuantumEtaSeconds: null,
                QuantumRemainingDistanceM: null,
                Power: null),
            Actor = new ActorDto(
                PlayerName: "Bearer leaked-token-value",
                Locomotion: "Seated",
                CrewRole: "Pilot",
                SeatName: @"C:\Users\SomeOperator\seat.cfg",
                OperatorMode: "Flight",
                UecBalance: 1000,
                CrimeStat: 0,
                LocationHierarchy: ["Stanton"],
                Jurisdiction: null,
                ArmisticeZone: false,
                Health: null,
                Oxygen: null,
                Hunger: null,
                Thirst: null,
                BodyTemperatureC: null,
                HeartRateBpm: null,
                GravityG: null,
                PressureAtm: null,
                IntoxicationLevel: null,
                ExternalTemperatureC: null,
                AmbientRadiationRate: null,
                BreathableAtmosphere: null,
                TrackedContractTitle: null,
                TrackedContractObjective: null)
        };

        var summary = new DiagnosticsSummary(5, 120, 60f, 55f, 30f, 24f, 1500, 7000);
        var path = exporter.Export(new SnapshotExportInput(
            LatestFrame: frame,
            DiscoveredActionIds: ["lights_toggle", "landing_gear_toggle"],
            DiagnosticsSummary: summary,
            PassphraseToRedact: sentinelPassphrase));

        Assert.True(File.Exists(path));
        Assert.StartsWith(_tempDir, path, StringComparison.OrdinalIgnoreCase);

        var json = File.ReadAllText(path);
        Assert.DoesNotContain(sentinelPassphrase, json, StringComparison.Ordinal);
        Assert.DoesNotContain("leaked-token-value", json, StringComparison.Ordinal);
        Assert.DoesNotContain("SomeOperator", json, StringComparison.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            Assert.DoesNotContain(userProfile, json, StringComparison.OrdinalIgnoreCase);
        }

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(TelemetryFrame.PinnedPatchStamp, doc.RootElement.GetProperty("patchStamp").GetString());
        Assert.Equal(SnapshotExporter.SdkPinReference, doc.RootElement.GetProperty("sdkShaRef").GetString());
        Assert.Equal(TelemetryFrame.CurrentSchemaVersion, doc.RootElement.GetProperty("schemaVersion").GetString());
        Assert.Equal(2, doc.RootElement.GetProperty("discoveredActionIds").GetArrayLength());
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
