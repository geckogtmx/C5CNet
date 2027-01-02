using System.Globalization;
using C5CNet.Core.Telemetry;

namespace C5CNet.Core.Catalog;

/// <summary>
/// ADR-016 Tier-1 data-driven SDK field catalog grounded in pinned <c>fields.toml</c>.
/// Evaluates <see cref="TelemetryFrame"/> values into formatted readouts and toggle states
/// without inventing data for absent fields.
/// </summary>
public sealed class SdkFieldCatalog
{
    public static SdkFieldCatalog Default { get; } = new();

    private readonly IReadOnlyList<SdkFieldDefinition> _ordered;
    private readonly Dictionary<string, Entry> _entries;

    private sealed record Entry(
        SdkFieldDefinition Definition,
        Func<TelemetryFrame, SdkFieldDefinition, SdkFieldSnapshot> Evaluator);

    public SdkFieldCatalog()
    {
        var list = BuildEntries();
        _ordered = list.Select(e => e.Definition).ToArray();
        _entries = list.ToDictionary(e => e.Definition.Id, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<SdkFieldDefinition> All => _ordered;

    public SdkFieldDefinition? GetById(string fieldId)
        => string.IsNullOrWhiteSpace(fieldId) ? null : _entries.GetValueOrDefault(fieldId)?.Definition;

    public bool TryGetById(string fieldId, out SdkFieldDefinition? definition)
    {
        definition = GetById(fieldId);
        return definition is not null;
    }

    public IReadOnlyList<SdkFieldDefinition> GetByToggleAction(string actionName)
    {
        if (string.IsNullOrWhiteSpace(actionName))
        {
            return Array.Empty<SdkFieldDefinition>();
        }

        return _ordered
            .Where(d => string.Equals(d.ToggleActionName, actionName, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    public SdkFieldSnapshot Evaluate(string fieldId, TelemetryFrame? frame)
    {
        if (string.IsNullOrWhiteSpace(fieldId) || !_entries.TryGetValue(fieldId, out var entry))
        {
            return new SdkFieldSnapshot(
                FieldId: fieldId ?? string.Empty,
                Label: fieldId ?? "UNKNOWN",
                LongLabel: "Unknown Field",
                Unit: null,
                Kind: SdkFieldKind.Enum,
                CadenceTier: CadenceTier.Slow4Hz,
                IsAvailable: false,
                DisplayText: "N/A",
                FormattedValue: "N/A");
        }

        if (frame is null)
        {
            return Unavailable(entry.Definition);
        }

        return entry.Evaluator(frame, entry.Definition);
    }

    public IReadOnlyList<SdkFieldSnapshot> EvaluateAll(TelemetryFrame? frame, CadenceTier? cadenceFilter = null)
    {
        var query = cadenceFilter is null
            ? _ordered
            : _ordered.Where(d => d.CadenceTier == cadenceFilter.Value);

        return query.Select(d => Evaluate(d.Id, frame)).ToArray();
    }

    private static List<Entry> BuildEntries()
    {
        var entries = new List<Entry>();

        void AddScalar(
            SdkFieldDefinition def,
            Func<TelemetryFrame, double?> getter)
            => entries.Add(new Entry(def, (f, d) => EvalNumeric(d, getter(f), ratioMax: null)));

        void AddGauge(
            SdkFieldDefinition def,
            Func<TelemetryFrame, GaugeDto?> getter)
            => entries.Add(new Entry(def, (f, d) =>
            {
                var g = getter(f);
                return g is null
                    ? Unavailable(d)
                    : EvalNumeric(d, g.Current, ratioMax: g.Max);
            }));

        void AddBool(
            SdkFieldDefinition def,
            Func<TelemetryFrame, bool?> getter)
            => entries.Add(new Entry(def, (f, d) => EvalBool(d, getter(f))));

        void AddAvailability(
            SdkFieldDefinition def,
            Func<TelemetryFrame, AvailabilityDto?> getter)
            => entries.Add(new Entry(def, (f, d) => EvalAvailability(d, getter(f))));

        void AddEnum(
            SdkFieldDefinition def,
            Func<TelemetryFrame, string?> getter,
            Func<string, string>? wordMap = null)
            => entries.Add(new Entry(def, (f, d) => EvalString(d, getter(f), wordMap)));

        void AddAnnunciator(
            string id,
            string label,
            string longLabel,
            Func<AnnunciatorsDto, string> getter)
            => entries.Add(new Entry(
                new SdkFieldDefinition(id, label, longLabel, SdkFieldKind.Enum, CadenceTier.Fast20Hz),
                (f, d) => EvalAnnunciator(d, f.Flight?.Annunciators is null ? null : getter(f.Flight.Annunciators))));

        // Flight instruments (20 Hz)
        AddScalar(
            new("alt", "ALT", "Altitude", SdkFieldKind.Scalar, CadenceTier.Fast20Hz,
                Unit: "m", Precision: 0, HighMagnitudeSentinel: 1_000_000,
                Summarize: SummarizeRule.ThousandK, SummarizeThreshold: 10_000),
            f => f.Flight?.AltitudeM);

        AddScalar(
            new("radar_alt", "R-ALT", "Radar Altitude", SdkFieldKind.Scalar, CadenceTier.Fast20Hz,
                Unit: "m", Precision: 1, HighMagnitudeSentinel: 1_000_000),
            f => f.Flight?.RadarAltitudeM);

        AddScalar(
            new("vsi", "VSI", "Vertical Speed", SdkFieldKind.Scalar, CadenceTier.Fast20Hz,
                Unit: "m/s", Precision: 1, Deadband: 0.05),
            f => f.Flight?.VerticalSpeedMps);

        AddScalar(
            new("speed", "SPEED", "Speed", SdkFieldKind.Scalar, CadenceTier.Fast20Hz,
                Unit: "km/h", Precision: 1, TransformMultiplier: 3.6),
            f => f.Flight?.SpeedMps);

        AddScalar(
            new("heading", "HDG", "Heading", SdkFieldKind.Scalar, CadenceTier.Fast20Hz,
                Unit: "°", Precision: 1),
            f => f.Flight?.HeadingDeg);

        AddScalar(
            new("h2_fuel", "H2 FUEL", "Hydrogen Fuel", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100,
                LowThresholds: new(Warning: 50, Danger: 20)),
            f => f.Flight?.HydrogenFuel);

        AddScalar(
            new("qt_fuel", "Q FUEL", "Quantum Fuel", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100,
                LowThresholds: new(Warning: 50, Danger: 20)),
            f => f.Flight?.QuantumFuel);

        AddScalar(
            new("boost_reserves", "BOOST", "Boost Reserves", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Precision: 2),
            f => f.Flight?.BoostReserves);

        AddBool(
            new("boost_engaged", "BST ON", "Boost Engaged", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                BoolOnWord: "ENGAGED", BoolOffWord: "OFF"),
            f => f.Flight?.BoostEngaged);

        AddBool(
            new("boost_critical", "BST CRIT", "Boost Reserves Critical", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                BoolOnWord: "CRITICAL", BoolOffWord: "NO"),
            f => f.Flight?.BoostCritical);

        AddScalar(
            new("g_current", "G", "G-Force", SdkFieldKind.Scalar, CadenceTier.Fast20Hz,
                Unit: "G", Precision: 1),
            f => f.Flight?.GMeter?.Current);

        AddScalar(
            new("g_max", "G MAX", "Peak G-Force", SdkFieldKind.Scalar, CadenceTier.Fast20Hz,
                Unit: "G", Precision: 1),
            f => f.Flight?.GMeter?.Max);

        // Mechanical flight state (20 Hz)
        AddBool(
            new("is_landed", "LANDED", "Landed", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                BoolOnWord: "LND", BoolOffWord: "AIR"),
            f => f.Flight?.IsLanded);

        AddEnum(
            new("gear", "GEAR", "Landing Gear", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_toggle_landing_system"),
            f => f.Flight?.GearState);

        AddEnum(
            new("vtol", "VTOL", "VTOL Thrusters", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_vtol_toggle"),
            f => f.Flight?.VtolState);

        AddEnum(
            new("transformation", "XFORM", "Transformation", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                CycleForwardAction: "v_transform_deploy", CycleBackAction: "v_transform_retract"),
            f => f.Flight?.TransformationState);

        // IFCS settings (20 Hz)
        AddAvailability(
            new("ifcs_coupled", "DECOUPLE", "Decoupled Flight Mode", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_vector_decoupling_toggle", InvertToggle: true),
            f => f.Flight?.Coupled);

        AddAvailability(
            new("ifcs_esp", "ESP", "Enhanced Stick Precision", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_toggle_esp"),
            f => f.Flight?.Esp);

        AddAvailability(
            new("ifcs_gravity_comp", "GRAVCOMP", "Gravity Compensation", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_gravity_compensation_toggle"),
            f => f.Flight?.IfcsGravityCompensation);

        AddAvailability(
            new("ifcs_g_safe", "G-SAFE", "G-Safe", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_toggle_gforce_safety"),
            f => f.Flight?.GSafe);

        AddAvailability(
            new("ifcs_cruise", "CRUISE", "Cruise Control", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_throttle_swap_mode"),
            f => f.Flight?.CruiseMode);

        AddAvailability(
            new("ifcs_speed_limiter", "SPD LIM", "Speed Limiter", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_speed_limiter_toggle"),
            f => f.Flight?.SpeedLimiter);

        AddAvailability(
            new("ifcs_prox_assist", "PROX", "Proximity Assist", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_proximity_assist_toggle"),
            f => f.Flight?.IfcsProximityAssist);

        AddAvailability(
            new("ifcs_prox_assist_landing", "PROX LND", "Proximity Assist (Landing)", SdkFieldKind.Enum, CadenceTier.Fast20Hz),
            f => f.Flight?.IfcsProximityAssistLanding);

        AddAvailability(
            new("ifcs_stability", "STAB", "Stability Assist", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_stability_toggle"),
            f => f.Flight?.IfcsStability);

        AddAvailability(
            new("ifcs_core", "CORE", "IFCS Core", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_core_toggle"),
            f => f.Flight?.IfcsCore);

        AddAvailability(
            new("ifcs_wind_comp", "WINDCOMP", "Wind Compensation", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_wind_compensation_toggle"),
            f => f.Flight?.IfcsWindCompensation);

        AddAvailability(
            new("ifcs_command_behaviour", "SURFACES", "Command Behaviour", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ToggleActionName: "v_ifcs_command_toggle"),
            f => f.Flight?.IfcsCommandBehaviour);

        AddBool(
            new("ifcs_spacebrake_boost", "BRK BST", "Spacebrake Engages Boost", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.IfcsSpacebreakEnablesBoost);

        AddBool(
            new("hud_adv_scm", "HUD SCM", "Advanced HUD (SCM)", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.AdvancedHudEnabledScm);

        AddBool(
            new("hud_adv_nav", "HUD NAV", "Advanced HUD (NAV)", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.AdvancedHudEnabledNav);

        AddBool(
            new("hud_labels", "HUD LBL", "Advanced HUD Labels", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.AdvancedHudLabels);

        AddBool(
            new("course_prediction", "CRS PRED", "Course Prediction", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.CoursePrediction);

        AddBool(
            new("ifcs_g_safe_boost_off", "GSF BST", "G-Safe Disabled By Boost", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.IfcsGSafeDisabledByBoost);

        AddBool(
            new("flight_light_amp", "FLT LAMP", "Cockpit Light Amplification", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.FlightLightAmplification);

        // Hull, Shields, Master Mode (20 Hz)
        AddScalar(
            new("hull", "HULL", "Hull Health", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100),
            f => f.Flight?.HullHealth);

        AddScalar(
            new("shields", "SHIELDS", "Shield Level", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100),
            f => f.Flight?.ShieldLevel);

        AddScalar(
            new("shield_front", "SHLD F", "Front Shield", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100),
            f => GetShieldFace(f.Flight?.ShieldFaces, 0));

        AddScalar(
            new("shield_back", "SHLD B", "Back Shield", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100),
            f => GetShieldFace(f.Flight?.ShieldFaces, 1));

        AddScalar(
            new("shield_left", "SHLD L", "Left Shield", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100),
            f => GetShieldFace(f.Flight?.ShieldFaces, 2));

        AddScalar(
            new("shield_right", "SHLD R", "Right Shield", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100),
            f => GetShieldFace(f.Flight?.ShieldFaces, 3));

        AddEnum(
            new("master_mode", "MODE", "Master Mode", SdkFieldKind.Enum, CadenceTier.Fast20Hz),
            f => f.Flight?.MasterMode,
            word => string.Equals(word, "Unknown", StringComparison.OrdinalIgnoreCase) ? "SMP" : word);

        AddBool(
            new("master_spooled", "SPOOLED", "Master Mode Spooled", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                BoolOnWord: "READY", BoolOffWord: "SPOOLING"),
            f => f.Flight?.MasterModeSpooled);

        // Quantum Travel (20 Hz)
        AddEnum(
            new("qt_state", "QT", "Quantum Travel", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ZeroSentinel: "---"),
            f => f.Flight?.QuantumState);

        AddScalar(
            new("qt_spool", "QT SPOOL", "Quantum Spool", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100),
            f => f.Flight?.QuantumSpoolRatio);

        AddScalar(
            new("qt_calib", "QT CAL", "Quantum Calibration", SdkFieldKind.Ratio01, CadenceTier.Fast20Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100),
            f => f.Flight?.QuantumCalibrationRatio);

        AddEnum(
            new("qt_dest", "QT DEST", "Quantum Destination", SdkFieldKind.Enum, CadenceTier.Fast20Hz,
                ZeroSentinel: "---"),
            f => f.Flight?.QuantumDestination);

        AddScalar(
            new("qt_eta", "QT ETA", "Quantum Arrival In", SdkFieldKind.Scalar, CadenceTier.Fast20Hz,
                Unit: "s", Precision: 0, Summarize: SummarizeRule.Duration),
            f => f.Flight?.QuantumEtaSeconds);

        AddScalar(
            new("qt_dist", "QT DIST", "Quantum Distance Left", SdkFieldKind.Scalar, CadenceTier.Fast20Hz,
                Unit: "m", Precision: 0, Summarize: SummarizeRule.Distance),
            f => f.Flight?.QuantumRemainingDistanceM);

        // Power (20 Hz)
        AddBool(new("pwr_plants", "PWRPLNT", "Powerplants", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.Power?.Powerplants);
        AddBool(new("pwr_engines", "ENG", "Engines", SdkFieldKind.Bool, CadenceTier.Fast20Hz, ToggleActionName: "v_power_toggle_thrusters"),
            f => f.Flight?.Power?.Engines);
        AddBool(new("pwr_weapons", "WPN", "Weapons Power", SdkFieldKind.Bool, CadenceTier.Fast20Hz, ToggleActionName: "v_power_toggle_weapons"),
            f => f.Flight?.Power?.Weapons);
        AddBool(new("pwr_coolers", "COOLERS", "Coolers", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.Power?.Coolers);
        AddBool(new("pwr_life_support", "LIFE SUP", "Life Support", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.Power?.LifeSupport);
        AddBool(new("pwr_gravity_gen", "GRAVGEN", "Gravity Generators", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.Power?.GravityGenerators);
        AddBool(new("pwr_sensors", "SENSORS", "Sensors", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.Power?.Sensors);
        AddBool(new("pwr_shields", "SHLD", "Shield Generators", SdkFieldKind.Bool, CadenceTier.Fast20Hz, ToggleActionName: "v_power_toggle_shields"),
            f => f.Flight?.Power?.ShieldGenerators);
        AddBool(new("pwr_shield_emitters", "SHLD EMT", "Shield Emitters", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Flight?.Power?.ShieldEmitters);
        AddBool(new("pwr_all", "PWR ALL", "All Power Systems", SdkFieldKind.Bool, CadenceTier.Fast20Hz, ToggleActionName: "v_power_toggle"),
            f => f.Flight?.Power is { } p
                ? p.Powerplants && p.Engines && p.Weapons && p.Coolers && p.ShieldGenerators
                : null);

        // Vehicle Identity, Lights & Doors
        AddEnum(new("veh_name", "SHIP", "Vehicle Name", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Flight?.ShipName);
        AddEnum(new("veh_class", "CLASS", "Vehicle Class", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Flight?.ClassName);
        AddEnum(new("veh_manufacturer", "MFR", "Manufacturer", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Flight?.Manufacturer);
        AddEnum(new("veh_type", "TYPE", "Vehicle Type", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Flight?.VehicleType);
        AddBool(new("lights", "LIGHTS", "Exterior Lights", SdkFieldKind.Bool, CadenceTier.Fast20Hz, ToggleActionName: "v_lights"),
            f => f.Flight?.LightsEnabled);
        AddEnum(new("doors_open", "DOORS", "Doors", SdkFieldKind.Enum, CadenceTier.Fast20Hz, ToggleActionName: "v_toggle_all_doors"),
            f => f.Flight?.DoorOpenState);
        AddEnum(new("doors_lock", "DOORLCK", "Door Locks", SdkFieldKind.Enum, CadenceTier.Fast20Hz, ToggleActionName: "v_toggle_all_doorlocks"),
            f => f.Flight?.DoorLockState);

        // Annunciators (20 Hz)
        AddAnnunciator("ann_pwr", "PWR", "Power Annunciator", a => a.Pwr);
        AddAnnunciator("ann_wpn", "WPN", "Weapons Annunciator", a => a.Wpn);
        AddAnnunciator("ann_thr", "THR", "Thrusters Annunciator", a => a.Thr);
        AddAnnunciator("ann_shld", "SHLD", "Shields Annunciator", a => a.Shld);
        AddAnnunciator("ann_cool", "COOL", "Cooling Annunciator", a => a.Cool);
        AddAnnunciator("ann_qdrv", "QDRV", "Quantum Drive Annunciator", a => a.Qdrv);
        AddAnnunciator("ann_radr", "RADR", "Radar Annunciator", a => a.Radr);
        AddAnnunciator("ann_prox", "PROX", "Proximity Annunciator", a => a.Prox);
        AddAnnunciator("ann_hit", "HIT", "Hit Annunciator", a => a.Hit);
        AddAnnunciator("ann_misl", "MISL", "Missile Annunciator", a => a.Misl);

        // Actor Vitals (4 Hz)
        AddGauge(
            new("health", "HEALTH", "Health", SdkFieldKind.Gauge, CadenceTier.Slow4Hz,
                Precision: 1, LowThresholds: new(Warning: 50, Danger: 25, Critical: 10)),
            f => f.Actor?.Health);

        AddGauge(
            new("oxygen", "OXYGEN", "Blood Oxygen", SdkFieldKind.Gauge, CadenceTier.Slow4Hz,
                Unit: "%", Precision: 0, TransformMultiplier: 100,
                LowThresholds: new(Warning: 50, Danger: 25, Critical: 10)),
            f => f.Actor?.Oxygen);

        AddGauge(
            new("hunger", "HUNGER", "Hunger", SdkFieldKind.Gauge, CadenceTier.Slow4Hz, Precision: 1),
            f => f.Actor?.Hunger);

        AddGauge(
            new("thirst", "THIRST", "Thirst", SdkFieldKind.Gauge, CadenceTier.Slow4Hz, Precision: 1),
            f => f.Actor?.Thirst);

        AddGauge(
            new("body_temp", "BODYTMP", "Body Temperature", SdkFieldKind.Gauge, CadenceTier.Slow4Hz,
                Unit: "°", Precision: 1,
                LowThresholds: new(Warning: 35.5, Danger: 35, Critical: 34),
                HighThresholds: new(Warning: 38, Danger: 39, Critical: 40)),
            f => f.Actor?.BodyTemperatureC);

        AddScalar(
            new("heart_rate", "HR", "Heart Rate", SdkFieldKind.Scalar, CadenceTier.Slow4Hz,
                Unit: "BPM", Precision: 0),
            f => f.Actor?.HeartRateBpm);

        AddScalar(
            new("gravity", "GRAV", "Local Gravity", SdkFieldKind.Scalar, CadenceTier.Slow4Hz,
                Unit: "G", Precision: 2),
            f => f.Actor?.GravityG);

        AddScalar(
            new("pressure", "PRESS", "Atmospheric Pressure", SdkFieldKind.Scalar, CadenceTier.Slow4Hz,
                Unit: "hPa", Precision: 0, TransformMultiplier: 1013.25),
            f => f.Actor?.PressureAtm);

        AddScalar(
            new("intoxication", "DRUG", "Intoxication Level", SdkFieldKind.Count, CadenceTier.Slow4Hz,
                Precision: 0, Levels: new[] { "SOBER", "MILD", "INTOXICATED", "OVERDOSED" }),
            f => f.Actor?.IntoxicationLevel);

        // Actor State & Economy (4 Hz)
        AddEnum(new("locomotion", "LOCO", "Locomotion State", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.Locomotion);
        AddEnum(new("crew_role", "ROLE", "Crew Role", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.CrewRole);
        AddEnum(new("seat_name", "SEAT", "Seat Name", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.SeatName);
        AddEnum(new("operator_mode", "OP MODE", "Operator Mode", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.OperatorMode);
        AddEnum(new("location", "LOCATION", "Location", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.LocationHierarchy is { Count: > 0 } h ? h[^1] : null);
        AddEnum(new("location_path", "LOC PATH", "Location Path", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.LocationHierarchy is { Count: > 0 } h ? string.Join(" / ", h) : null);
        AddEnum(new("location_system", "SYSTEM", "Star System", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.LocationHierarchy is { Count: > 0 } h ? h[0] : null);
        AddEnum(new("jurisdiction", "LAW", "Jurisdiction", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.Jurisdiction);
        AddBool(new("armistice_zone", "ARM ZONE", "Armistice Zone", SdkFieldKind.Bool, CadenceTier.Slow4Hz,
                BoolOnWord: "ARMISTICE", BoolOffWord: "OPEN"),
            f => f.Actor?.ArmisticeZone);
        AddScalar(new("uec", "UEC", "UEC Balance", SdkFieldKind.Count, CadenceTier.Slow4Hz,
                Unit: "aUEC", Precision: 0, ZeroSentinel: "---"),
            f => f.Actor?.UecBalance);
        AddScalar(new("crime_stat", "CS", "CrimeStat", SdkFieldKind.Count, CadenceTier.Slow4Hz, Precision: 0),
            f => f.Actor?.CrimeStat);
        AddEnum(new("player_name", "PILOT", "Player Name", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.PlayerName);
        AddEnum(new("tracked_contract", "CONTRACT", "Tracked Contract", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.TrackedContractTitle);
        AddEnum(new("tracked_objective", "OBJ", "Contract Objective", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Actor?.TrackedContractObjective);

        // Actor Environment (4 Hz)
        AddScalar(
            new("ext_temp", "EXT TMP", "External Temperature", SdkFieldKind.Scalar, CadenceTier.Slow4Hz,
                Unit: "°C", Precision: 1,
                LowThresholds: new(Warning: -20),
                HighThresholds: new(Warning: 40)),
            f => f.Actor?.ExternalTemperatureC);

        AddScalar(
            new("ambient_radiation", "RAD", "Ambient Radiation", SdkFieldKind.Scalar, CadenceTier.Slow4Hz,
                Precision: 3, HighThresholds: new(Warning: 0.3, Danger: 0.7, Critical: 1.5)),
            f => f.Actor?.AmbientRadiationRate);

        AddBool(
            new("breathable", "BREATH", "Breathable Atmosphere", SdkFieldKind.Bool, CadenceTier.Slow4Hz,
                BoolOnWord: "BREATHABLE", BoolOffWord: "HAZARDOUS"),
            f => f.Actor?.BreathableAtmosphere);

        // Weapons (20 Hz)
        AddBool(new("wpn_gimbal", "GIMBAL", "Weapon Gimbals", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                ToggleActionName: "v_weapon_gimbals_state_toggle", InvertToggle: true),
            f => f.Weapons?.Settings?.GimbalsLocked);
        AddBool(new("wpn_stagger", "STAGGER", "Staggered Fire", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                ToggleActionName: "v_weapon_staggered_fire_toggle"),
            f => f.Weapons?.Settings?.StaggeredFire);
        AddBool(new("wpn_prec_lines", "PREC LN", "Precision Aiming Lines", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                ToggleActionName: "v_weapon_pip_prec_line_toggle"),
            f => f.Weapons?.Settings?.PrecisionLines);
        AddBool(new("wpn_single_pip", "PIP MODE", "Single Pip Mode", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                ToggleActionName: "v_weapon_pip_combination_type_toggle"),
            f => f.Weapons?.Settings?.UseSinglePips);
        AddBool(new("wpn_lag_pip", "LEAD/LAG", "Lag Pips", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                ToggleActionName: "v_weapon_pip_toggle_lead_lag"),
            f => f.Weapons?.Settings?.UseLagPips);
        AddBool(new("wpn_pip_fade", "PIP FADE", "Fading Pips", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                ToggleActionName: "v_weapon_pip_fade_toggle"),
            f => f.Weapons?.Settings?.UseFadingPips);
        AddBool(new("wpn_magnified", "MAGNIFY", "Magnified Weapon UI", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                ToggleActionName: "v_weapon_ui_scale_toggle"),
            f => f.Weapons?.Settings?.MagnifiedUi);

        AddScalar(new("wpn_decoys", "DECOY", "Decoy Charges", SdkFieldKind.Count, CadenceTier.Fast20Hz, Precision: 0),
            f => f.Weapons?.DecoyCount);
        AddScalar(new("wpn_noise", "NOISE", "Noise Charges", SdkFieldKind.Count, CadenceTier.Fast20Hz, Precision: 0),
            f => f.Weapons?.NoiseCount);
        AddScalar(new("wpn_ready_count", "RDY", "Weapons Ready To Fire", SdkFieldKind.Count, CadenceTier.Fast20Hz, Precision: 0),
            f => f.Weapons is null ? null : f.Weapons.Weapons.Count(w => w.ReadyToFire));
        AddScalar(new("wpn_total_count", "WPNS", "Weapons Installed", SdkFieldKind.Count, CadenceTier.Fast20Hz, Precision: 0),
            f => f.Weapons is null ? null : f.Weapons.Weapons.Count);
        AddEnum(new("wpn_preset_name", "PRESET", "Active Weapon Preset", SdkFieldKind.Enum, CadenceTier.Fast20Hz, ZeroSentinel: "---"),
            f => f.Weapons?.PresetName);

        // Turret & Cross-Frame (20 Hz)
        AddBool(new("turret_light_amp", "TUR LAMP", "Turret Light Amplification", SdkFieldKind.Bool, CadenceTier.Fast20Hz),
            f => f.Turret?.LightAmplification);
        AddBool(new("light_amp", "LAMP", "Light Amplification", SdkFieldKind.Bool, CadenceTier.Fast20Hz,
                ToggleActionName: "v_light_amplification_toggle"),
            f => f.Turret is not null ? f.Turret.LightAmplification : f.Flight?.FlightLightAmplification);

        // Diagnostics (4 Hz)
        AddScalar(new("fps", "FPS", "Frame Rate", SdkFieldKind.Scalar, CadenceTier.Slow4Hz, Unit: "fps", Precision: 0),
            f => f.Diagnostics?.ClientFps);
        AddScalar(new("frame_ms", "FRAME", "Frame Time", SdkFieldKind.Scalar, CadenceTier.Slow4Hz, Unit: "ms", Precision: 1),
            f => f.Diagnostics?.FrameTimeMs);
        AddScalar(new("vram", "VRAM", "Video Memory Used", SdkFieldKind.Count, CadenceTier.Slow4Hz, Unit: "MB", Precision: 0),
            f => f.Diagnostics?.VramUsedMb);
        AddScalar(new("ping", "PING", "Ping", SdkFieldKind.Scalar, CadenceTier.Slow4Hz, Unit: "ms", Precision: 0),
            f => f.Diagnostics?.PingMs);
        AddScalar(new("packet_loss", "LOSS", "Packet Loss", SdkFieldKind.Scalar, CadenceTier.Slow4Hz, Unit: "%", Precision: 1),
            f => f.Diagnostics?.PacketLossPercent);
        AddScalar(new("server_fps", "SRV FPS", "Server Frame Rate", SdkFieldKind.Scalar, CadenceTier.Slow4Hz, Unit: "fps", Precision: 0),
            f => f.Diagnostics?.ServerFps);
        AddEnum(new("shard_name", "SHARD", "Shard", SdkFieldKind.Enum, CadenceTier.Slow4Hz, ZeroSentinel: "---"),
            f => f.Diagnostics?.ShardName);

        return entries;
    }

    private static double? GetShieldFace(IReadOnlyList<float>? faces, int index)
        => faces is not null && index < faces.Count ? faces[index] : null;

    private static SdkFieldSnapshot Unavailable(SdkFieldDefinition def, string? overrideText = null)
    {
        var text = overrideText ?? def.ZeroSentinel ?? "N/A";
        return new SdkFieldSnapshot(
            FieldId: def.Id,
            Label: def.Label,
            LongLabel: def.LongLabel,
            Unit: def.Unit,
            Kind: def.Kind,
            CadenceTier: def.CadenceTier,
            IsAvailable: false,
            DisplayText: text,
            FormattedValue: text,
            ToggleActionName: def.ToggleActionName,
            InvertToggle: def.InvertToggle);
    }

    private static SdkFieldSnapshot EvalNumeric(SdkFieldDefinition def, double? rawValue, double? ratioMax)
    {
        if (rawValue is null)
        {
            return Unavailable(def);
        }

        var raw = rawValue.Value;
        if (!double.IsFinite(raw) || (def.HighMagnitudeSentinel is { } mag && Math.Abs(raw) >= mag))
        {
            return Unavailable(def, "—");
        }

        if (def.ZeroSentinel is not null && raw == 0d)
        {
            return Unavailable(def, def.ZeroSentinel);
        }

        var value = def.TransformMultiplier is { } mult ? raw * mult : raw;
        if (def.Deadband is { } db && Math.Abs(value) < db)
        {
            value = 0d;
        }

        double? normalizedRatio = def.Kind switch
        {
            SdkFieldKind.Ratio01 => Math.Clamp(raw, 0d, 1d),
            SdkFieldKind.Gauge when ratioMax is > 0d => Math.Clamp(raw / ratioMax.Value, 0d, 1d),
            _ => null
        };

        var alert = EvaluateThresholds(value, def.LowThresholds, def.HighThresholds);

        if (def.Levels is { Count: > 0 } levels)
        {
            var idx = Math.Clamp((int)Math.Round(value, MidpointRounding.AwayFromZero), 0, levels.Count - 1);
            var levelWord = levels[idx];
            return new SdkFieldSnapshot(
                def.Id, def.Label, def.LongLabel, def.Unit, def.Kind, def.CadenceTier,
                IsAvailable: true, DisplayText: levelWord, FormattedValue: levelWord,
                NumericValue: value, NormalizedRatio: normalizedRatio, AlertState: alert,
                ToggleActionName: def.ToggleActionName, InvertToggle: def.InvertToggle);
        }

        var (formattedValue, displayText) = FormatNumeric(def, value);
        return new SdkFieldSnapshot(
            def.Id, def.Label, def.LongLabel, def.Unit, def.Kind, def.CadenceTier,
            IsAvailable: true, DisplayText: displayText, FormattedValue: formattedValue,
            NumericValue: value, NormalizedRatio: normalizedRatio, AlertState: alert,
            ToggleActionName: def.ToggleActionName, InvertToggle: def.InvertToggle);
    }

    private static (string FormattedValue, string DisplayText) FormatNumeric(SdkFieldDefinition def, double value)
    {
        switch (def.Summarize)
        {
            case SummarizeRule.Duration:
            {
                var secs = Math.Max(0, (long)Math.Ceiling(value));
                var ts = TimeSpan.FromSeconds(secs);
                var text = ts.TotalHours >= 1
                    ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                    : $"{ts.Minutes}:{ts.Seconds:D2}";
                return (text, text);
            }
            case SummarizeRule.Distance:
            {
                var m = Math.Max(0d, value);
                var text = m < 1_000d
                    ? $"{m.ToString("F0", CultureInfo.InvariantCulture)} m"
                    : m < 1_000_000d
                        ? $"{(m / 1_000d).ToString("F1", CultureInfo.InvariantCulture)} km"
                        : m < 1_000_000_000d
                            ? $"{(m / 1_000_000d).ToString("F2", CultureInfo.InvariantCulture)} Mm"
                            : $"{(m / 1_000_000_000d).ToString("F2", CultureInfo.InvariantCulture)} Gm";
                return (text, text);
            }
            case SummarizeRule.ThousandK when def.SummarizeThreshold is { } threshold && Math.Abs(value) >= threshold:
            {
                var text = $"{(value / 1_000d).ToString("F1", CultureInfo.InvariantCulture)}k";
                var display = string.IsNullOrEmpty(def.Unit) ? text : $"{text} {def.Unit}";
                return (text, display);
            }
            default:
            {
                var format = $"F{def.Precision}";
                var numText = value.ToString(format, CultureInfo.InvariantCulture);
                if (string.IsNullOrEmpty(def.Unit))
                {
                    return (numText, numText);
                }

                var sep = def.Unit is "%" or "°" or "°C" ? string.Empty : " ";
                return (numText, $"{numText}{sep}{def.Unit}");
            }
        }
    }

    private static FieldAlertState EvaluateThresholds(double value, ThresholdBand? low, ThresholdBand? high)
    {
        if (low is null && high is null)
        {
            return FieldAlertState.None;
        }

        if (low?.Critical is { } lc && value <= lc) return FieldAlertState.Critical;
        if (high?.Critical is { } hc && value >= hc) return FieldAlertState.Critical;

        if (low?.Danger is { } ld && value <= ld) return FieldAlertState.Danger;
        if (high?.Danger is { } hd && value >= hd) return FieldAlertState.Danger;

        if (low?.Warning is { } lw && value <= lw) return FieldAlertState.Warning;
        if (high?.Warning is { } hw && value >= hw) return FieldAlertState.Warning;

        return FieldAlertState.Nominal;
    }

    private static SdkFieldSnapshot EvalBool(SdkFieldDefinition def, bool? rawValue)
    {
        if (rawValue is null)
        {
            return Unavailable(def);
        }

        var effective = def.InvertToggle ? !rawValue.Value : rawValue.Value;
        var text = effective ? (def.BoolOnWord ?? "ON") : (def.BoolOffWord ?? "OFF");

        return new SdkFieldSnapshot(
            def.Id, def.Label, def.LongLabel, def.Unit, def.Kind, def.CadenceTier,
            IsAvailable: true, DisplayText: text, FormattedValue: text,
            IsEnabled: true, IsActive: effective,
            ToggleActionName: def.ToggleActionName, InvertToggle: def.InvertToggle);
    }

    private static SdkFieldSnapshot EvalAvailability(SdkFieldDefinition def, AvailabilityDto? rawValue)
    {
        if (rawValue is null)
        {
            return Unavailable(def);
        }

        if (!rawValue.Enabled)
        {
            return new SdkFieldSnapshot(
                def.Id, def.Label, def.LongLabel, def.Unit, def.Kind, def.CadenceTier,
                IsAvailable: false, DisplayText: "N/A", FormattedValue: "N/A",
                IsEnabled: false, IsActive: false, AlertState: FieldAlertState.Off,
                ToggleActionName: def.ToggleActionName, InvertToggle: def.InvertToggle);
        }

        var effective = def.InvertToggle ? !rawValue.Active : rawValue.Active;
        var text = effective ? "ON" : "OFF";

        return new SdkFieldSnapshot(
            def.Id, def.Label, def.LongLabel, def.Unit, def.Kind, def.CadenceTier,
            IsAvailable: true, DisplayText: text, FormattedValue: text,
            IsEnabled: true, IsActive: effective,
            AlertState: effective ? FieldAlertState.Nominal : FieldAlertState.Off,
            ToggleActionName: def.ToggleActionName, InvertToggle: def.InvertToggle);
    }

    private static SdkFieldSnapshot EvalString(
        SdkFieldDefinition def,
        string? rawValue,
        Func<string, string>? wordMap)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return Unavailable(def);
        }

        var mapped = wordMap is not null ? wordMap(rawValue) : rawValue;
        if (def.ZeroSentinel is not null &&
            string.Equals(mapped, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            return Unavailable(def, def.ZeroSentinel);
        }

        return new SdkFieldSnapshot(
            def.Id, def.Label, def.LongLabel, def.Unit, def.Kind, def.CadenceTier,
            IsAvailable: true, DisplayText: mapped, FormattedValue: mapped,
            ToggleActionName: def.ToggleActionName, InvertToggle: def.InvertToggle);
    }

    private static SdkFieldSnapshot EvalAnnunciator(SdkFieldDefinition def, string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return Unavailable(def);
        }

        var alert = state switch
        {
            "Nominal" => FieldAlertState.Nominal,
            "MinorOn" => FieldAlertState.Caution,
            "MinorFlashing" => FieldAlertState.Warning,
            "MajorOn" => FieldAlertState.Danger,
            "MajorFlashing" => FieldAlertState.Critical,
            _ => FieldAlertState.Off
        };

        return new SdkFieldSnapshot(
            def.Id, def.Label, def.LongLabel, def.Unit, def.Kind, def.CadenceTier,
            IsAvailable: true, DisplayText: state, FormattedValue: state,
            AlertState: alert);
    }
}
