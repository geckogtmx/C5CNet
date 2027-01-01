namespace C5CNet.Core.Telemetry;

/// <summary>
/// Normalized, immutable telemetry frame mapped strictly from pinned
/// <c>sc.game.telemetry.v1.TelemetryStreamResponse</c> messages.
/// Absent sections or unset optional fields remain <see langword="null"/> (never fabricated as 0).
/// </summary>
public sealed record TelemetryFrame
{
    public const string CurrentSchemaVersion = "1.1.0";
    public const string PinnedPatchStamp = "Alpha 5.0 (sc-5.0.5)";

    public string SchemaVersion { get; init; } = CurrentSchemaVersion;
    public string PatchStamp { get; init; } = PinnedPatchStamp;
    public DateTimeOffset ReceivedAtUtc { get; init; }
    public ulong? Sequence { get; init; }
    public long? GameTimeUnixMs { get; init; }

    public GameSessionDto? Game { get; init; }
    public DiagnosticsDto? Diagnostics { get; init; }
    public FlightDto? Flight { get; init; }
    public WeaponsDto? Weapons { get; init; }
    public TurretDto? Turret { get; init; }
    public ActorDto? Actor { get; init; }
}

public sealed record GaugeDto(float Current, float Max);

public sealed record AvailabilityDto(bool Enabled, bool Active);

public sealed record GameSessionDto(
    string State,
    bool MenuOpen,
    string? GameMode);

public sealed record DiagnosticsDto(
    float ClientFps,
    float FrameTimeMs,
    float? ServerFps,
    float? PingMs,
    float? PacketLossPercent,
    uint? BitsPerSecondIn,
    uint? VramUsedMb,
    uint? VramBudgetMb,
    string? ShardName);

public sealed record FlightDto(
    string? ShipName,
    string? ClassName,
    string? Manufacturer,
    string VehicleType,
    bool LightsEnabled,
    float? HullHealth,
    float? ShieldLevel,
    IReadOnlyList<float>? ShieldFaces,
    string? MasterMode,
    bool? MasterModeSpooled,
    string? DoorOpenState,
    string? DoorLockState,
    bool? IsLanded,
    string? GearState,
    string? VtolState,
    float? SpeedMps,
    float? AltitudeM,
    float? RadarAltitudeM,
    float? VerticalSpeedMps,
    float? HeadingDeg,
    float? HydrogenFuel,
    float? QuantumFuel,
    GaugeDto? GMeter,
    bool? BoostEngaged,
    float? BoostReserves,
    bool? BoostCritical,
    AvailabilityDto? Coupled,
    AvailabilityDto? CruiseMode,
    AvailabilityDto? SpeedLimiter,
    AvailabilityDto? GSafe,
    AvailabilityDto? Esp,
    string? QuantumState,
    float? QuantumSpoolRatio,
    float? QuantumCalibrationRatio,
    string? QuantumDestination,
    float? QuantumEtaSeconds,
    double? QuantumRemainingDistanceM,
    PowerDto? Power,
    AnnunciatorsDto? Annunciators = null,
    string? TransformationState = null,
    AvailabilityDto? IfcsGravityCompensation = null,
    AvailabilityDto? IfcsProximityAssist = null,
    AvailabilityDto? IfcsProximityAssistLanding = null,
    AvailabilityDto? IfcsStability = null,
    AvailabilityDto? IfcsCore = null,
    AvailabilityDto? IfcsWindCompensation = null,
    AvailabilityDto? IfcsCommandBehaviour = null,
    bool? IfcsSpacebreakEnablesBoost = null,
    bool? AdvancedHudEnabledScm = null,
    bool? AdvancedHudEnabledNav = null,
    bool? AdvancedHudLabels = null,
    bool? CoursePrediction = null,
    bool? IfcsGSafeDisabledByBoost = null,
    bool? FlightLightAmplification = null);

public sealed record AnnunciatorsDto(
    string Pwr,
    string Wpn,
    string Thr,
    string Shld,
    string Cool,
    string Qdrv,
    string Radr,
    string Prox,
    string Hit,
    string Misl);

public sealed record WeaponsDto(
    WeaponsSettingsDto? Settings,
    uint PresetIndex,
    string? PresetName,
    IReadOnlyList<WeaponStateDto> Weapons,
    uint? DecoyCount,
    uint? NoiseCount);

public sealed record WeaponsSettingsDto(
    bool FallbackConvergenceDistance,
    bool MagnifiedUi,
    bool PrecisionLines,
    bool StaggeredFire,
    bool UseLagPips,
    bool UseSinglePips,
    bool UseFadingPips,
    bool GimbalsLocked);

public sealed record WeaponStateDto(
    string Name,
    bool IsPowered,
    bool ReadyToFire,
    bool ContainedInPreset);

public sealed record TurretDto(
    bool LightAmplification);

public sealed record PowerDto(
    bool Powerplants,
    bool Engines,
    bool Weapons,
    bool Coolers,
    bool LifeSupport,
    bool GravityGenerators,
    bool Sensors,
    bool ShieldGenerators,
    bool ShieldEmitters);

public sealed record ActorDto(
    string? PlayerName,
    string? Locomotion,
    string? CrewRole,
    string? SeatName,
    string? OperatorMode,
    long? UecBalance,
    uint? CrimeStat,
    IReadOnlyList<string> LocationHierarchy,
    string? Jurisdiction,
    bool? ArmisticeZone,
    GaugeDto? Health,
    GaugeDto? Oxygen,
    GaugeDto? Hunger,
    GaugeDto? Thirst,
    GaugeDto? BodyTemperatureC,
    float? HeartRateBpm,
    float? GravityG,
    float? PressureAtm,
    int? IntoxicationLevel,
    float? ExternalTemperatureC,
    float? AmbientRadiationRate,
    bool? BreathableAtmosphere,
    string? TrackedContractTitle,
    string? TrackedContractObjective);
