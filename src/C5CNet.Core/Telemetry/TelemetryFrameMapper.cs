using Sc.Game.Telemetry.V1;

namespace C5CNet.Core.Telemetry;

/// <summary>
/// Maps raw <see cref="TelemetryStreamResponse"/> protobuf messages into
/// <see cref="TelemetryFrame"/> DTOs without inventing fake defaults for missing data.
/// </summary>
public static class TelemetryFrameMapper
{
    public static TelemetryFrame Map(
        TelemetryStreamResponse response,
        DateTimeOffset? receivedAtUtc = null,
        TrackedContractCache? contractCache = null)
    {
        ArgumentNullException.ThrowIfNull(response);

        return new TelemetryFrame
        {
            ReceivedAtUtc = receivedAtUtc ?? DateTimeOffset.UtcNow,
            Sequence = response.Header is not null ? response.Header.Sequence : null,
            GameTimeUnixMs = response.Header is not null ? response.Header.GameTimeUnixMs : null,
            Game = MapGame(response.Game),
            Diagnostics = MapDiagnostics(response.Game?.Debug),
            Flight = MapFlight(response.Vehicle?.State),
            Weapons = MapWeapons(response.Weapons),
            Turret = MapTurret(response.Turret),
            Actor = MapActor(response.Actor, contractCache)
        };
    }

    private static GameSessionDto? MapGame(GameFrame? game)
    {
        if (game is null)
        {
            return null;
        }

        return new GameSessionDto(
            State: MapGameState(game.State),
            MenuOpen: game.MenuOpen,
            GameMode: NonEmptyOrNull(game.GameMode));
    }

    private static DiagnosticsDto? MapDiagnostics(GameDebugInfo? debug)
    {
        if (debug is null)
        {
            return null;
        }

        return new DiagnosticsDto(
            ClientFps: debug.Fps,
            FrameTimeMs: debug.FrameTimeMs,
            ServerFps: debug.Server?.Fps,
            PingMs: debug.Network?.PingMs,
            PacketLossPercent: debug.Network?.PacketLossPercent,
            BitsPerSecondIn: debug.Network?.BitsPerSecondIn,
            VramUsedMb: debug.Vram?.UsedMb,
            VramBudgetMb: debug.Vram?.BudgetMb,
            ShardName: debug.HasShardName ? NonEmptyOrNull(debug.ShardName) : null);
    }

    private static FlightDto? MapFlight(VehicleState? v)
    {
        if (v is null)
        {
            return null;
        }

        var flight = v.Flight;
        var state = flight?.State;
        var settings = flight?.Settings;
        var inst = flight?.Instruments;
        var qt = v.QuantumTravel;

        return new FlightDto(
            ShipName: NonEmptyOrNull(v.Name),
            ClassName: NonEmptyOrNull(v.ClassName),
            Manufacturer: NonEmptyOrNull(v.Manufacturer),
            VehicleType: MapVehicleType(v.Type),
            LightsEnabled: v.LightsEnabled,
            HullHealth: v.HasHealth ? v.Health : null,
            ShieldLevel: v.Shields is not null ? v.Shields.Level : null,
            ShieldFaces: v.Shields is not null && v.Shields.Faces.Count > 0 ? v.Shields.Faces.ToArray() : null,
            MasterMode: v.MasterMode is not null ? MapMasterMode(v.MasterMode.Mode) : null,
            MasterModeSpooled: v.MasterMode is not null ? v.MasterMode.Spooled : null,
            DoorOpenState: v.Doors is not null ? MapDoorOpen(v.Doors.OpenState) : null,
            DoorLockState: v.Doors is not null ? MapDoorLock(v.Doors.LockState) : null,
            IsLanded: state is not null ? state.IsLanded : null,
            GearState: state is not null && state.HasGear ? MapDeployment(state.Gear) : null,
            VtolState: state is not null && state.HasVtol ? MapDeployment(state.Vtol) : null,
            SpeedMps: inst is not null ? inst.Speed : null,
            AltitudeM: inst is not null && inst.HasAltitude ? inst.Altitude : null,
            RadarAltitudeM: inst is not null ? inst.RadarAltitude : null,
            VerticalSpeedMps: inst is not null ? inst.VerticalSpeedIndicator : null,
            HeadingDeg: inst is not null ? inst.Heading : null,
            HydrogenFuel: inst is not null ? inst.HydrogenFuel : null,
            QuantumFuel: inst is not null && inst.HasQuantumFuel ? inst.QuantumFuel : null,
            GMeter: ToGauge(inst?.GMeter),
            BoostEngaged: inst?.Boost is not null ? inst.Boost.Engaged : null,
            BoostReserves: inst?.Boost is not null ? inst.Boost.Reserves : null,
            BoostCritical: inst?.Boost is not null ? inst.Boost.Critical : null,
            Coupled: ToAvailability(settings?.IfcsCoupled),
            CruiseMode: ToAvailability(settings?.IfcsCruiseMode),
            SpeedLimiter: ToAvailability(settings?.IfcsSpeedLimiter),
            GSafe: ToAvailability(settings?.IfcsGSafe),
            Esp: ToAvailability(settings?.IfcsEsp),
            QuantumState: qt is not null ? MapQuantumState(qt.State) : null,
            QuantumSpoolRatio: qt is not null ? qt.SpoolRatio : null,
            QuantumCalibrationRatio: qt is not null ? qt.CalibrationRatio : null,
            QuantumDestination: qt?.Destination is not null ? NonEmptyOrNull(qt.Destination.DisplayName) : null,
            QuantumEtaSeconds: qt is not null && qt.HasEtaSeconds ? qt.EtaSeconds : null,
            QuantumRemainingDistanceM: qt is not null && qt.HasRemainingDistanceM ? qt.RemainingDistanceM : null,
            Power: MapPower(v.Power),
            Annunciators: MapAnnunciators(v.Annunciators),
            TransformationState: state is not null && state.HasTransformation ? MapDeployment(state.Transformation) : null,
            IfcsGravityCompensation: ToAvailability(settings?.IfcsGravityCompensation),
            IfcsProximityAssist: ToAvailability(settings?.IfcsProximityAssist),
            IfcsProximityAssistLanding: ToAvailability(settings?.IfcsProximityAssistLanding),
            IfcsStability: ToAvailability(settings?.IfcsStability),
            IfcsCore: ToAvailability(settings?.IfcsCore),
            IfcsWindCompensation: ToAvailability(settings?.IfcsWindCompensation),
            IfcsCommandBehaviour: ToAvailability(settings?.IfcsCommandBehaviour),
            IfcsSpacebreakEnablesBoost: settings is not null ? settings.IfcsSpacebreakEnablesBoost : null,
            AdvancedHudEnabledScm: settings is not null ? settings.AdvancedHudEnabledScm : null,
            AdvancedHudEnabledNav: settings is not null ? settings.AdvancedHudEnabledNav : null,
            AdvancedHudLabels: settings is not null ? settings.AdvancedHudLabels : null,
            CoursePrediction: settings is not null ? settings.CoursePrediction : null,
            IfcsGSafeDisabledByBoost: settings is not null ? settings.IfcsGSafeDisabledByBoost : null,
            FlightLightAmplification: settings is not null ? settings.FlightLightAmplification : null);
    }

    private static AnnunciatorsDto? MapAnnunciators(VehicleAnnunciator? annunciators)
    {
        if (annunciators is null)
        {
            return null;
        }

        return new AnnunciatorsDto(
            Pwr: MapAnnunciatorState(annunciators.Pwr),
            Wpn: MapAnnunciatorState(annunciators.Wpn),
            Thr: MapAnnunciatorState(annunciators.Thr),
            Shld: MapAnnunciatorState(annunciators.Shld),
            Cool: MapAnnunciatorState(annunciators.Cool),
            Qdrv: MapAnnunciatorState(annunciators.Qdrv),
            Radr: MapAnnunciatorState(annunciators.Radr),
            Prox: MapAnnunciatorState(annunciators.Prox),
            Hit: MapAnnunciatorState(annunciators.Hit),
            Misl: MapAnnunciatorState(annunciators.Misl));
    }

    private static WeaponsDto? MapWeapons(WeaponsFrame? weapons)
    {
        if (weapons is null)
        {
            return null;
        }

        var settings = weapons.Settings is null
            ? null
            : new WeaponsSettingsDto(
                FallbackConvergenceDistance: weapons.Settings.FallbackConvergenceDistance,
                MagnifiedUi: weapons.Settings.MagnifiedUi,
                PrecisionLines: weapons.Settings.PrecisionLines,
                StaggeredFire: weapons.Settings.StaggeredFire,
                UseLagPips: weapons.Settings.UseLagPips,
                UseSinglePips: weapons.Settings.UseSinglePips,
                UseFadingPips: weapons.Settings.UseFadingPips,
                GimbalsLocked: weapons.Settings.GimbalsLocked);

        var items = weapons.Weapons
            .Select(w => new WeaponStateDto(
                Name: w.Name,
                IsPowered: w.IsPowered,
                ReadyToFire: w.ReadyToFire,
                ContainedInPreset: w.ContainedInPreset))
            .ToArray();

        return new WeaponsDto(
            Settings: settings,
            PresetIndex: weapons.PresetIndex,
            PresetName: NonEmptyOrNull(weapons.PresetName),
            Weapons: items,
            DecoyCount: SumCountermeasures(weapons.Countermeasures, Countermeasures.Types.CountermeasureType.Decoy),
            NoiseCount: SumCountermeasures(weapons.Countermeasures, Countermeasures.Types.CountermeasureType.Noise));
    }

    private static uint? SumCountermeasures(
        Google.Protobuf.Collections.RepeatedField<Countermeasures> countermeasures,
        Countermeasures.Types.CountermeasureType type)
    {
        uint total = 0;
        var found = false;
        foreach (var cm in countermeasures)
        {
            if (cm.Type == type)
            {
                total += cm.Amount;
                found = true;
            }
        }

        return found ? total : null;
    }

    private static TurretDto? MapTurret(TurretFrame? turret)
        => turret is null ? null : new TurretDto(LightAmplification: turret.LightAmplification);

    private static PowerDto? MapPower(VehiclePowerState? power)
    {
        if (power is null)
        {
            return null;
        }

        return new PowerDto(
            Powerplants: power.Powerplants,
            Engines: power.Engines,
            Weapons: power.Weapons,
            Coolers: power.Coolers,
            LifeSupport: power.LifeSupport,
            GravityGenerators: power.GravityGenerators,
            Sensors: power.Sensors,
            ShieldGenerators: power.ShieldGenerators,
            ShieldEmitters: power.ShieldEmitters);
    }

    private static ActorDto? MapActor(ActorFrame? actor, TrackedContractCache? contractCache = null)
    {
        if (actor is null || (actor.State is null && actor.Vitals is null && actor.Environment is null))
        {
            return null;
        }

        var st = actor.State;
        var vit = actor.Vitals;
        var env = actor.Environment;
        var loc = st?.Location;
        var contract = st is null
            ? null
            : (contractCache is not null ? contractCache.Resolve(st.TrackedContract) : st.TrackedContract?.Details);

        var hierarchy = loc is not null
            ? loc.Hierarchy.Select(h => NonEmptyOrNull(h.DisplayName) ?? h.Id).Where(s => !string.IsNullOrEmpty(s)).ToArray()
            : Array.Empty<string>();

        return new ActorDto(
            PlayerName: st is not null ? NonEmptyOrNull(st.PlayerName) : null,
            Locomotion: st is not null ? MapLocomotion(st.Locomotion) : null,
            CrewRole: st is not null && st.CrewRole != ActorCrewRole.Unspecified ? MapCrewRole(st.CrewRole) : null,
            SeatName: st is not null ? NonEmptyOrNull(st.SeatName) : null,
            OperatorMode: st is not null && st.HasOperatorMode ? MapOperatorMode(st.OperatorMode) : null,
            UecBalance: st is not null ? st.UecBalance : null,
            CrimeStat: st is not null ? st.CrimeStat : null,
            LocationHierarchy: hierarchy,
            Jurisdiction: loc?.Jurisdiction is not null ? NonEmptyOrNull(loc.Jurisdiction.DisplayName) : null,
            ArmisticeZone: loc is not null ? loc.ArmisticeZone : null,
            Health: ToGauge(vit?.Health),
            Oxygen: ToGauge(vit?.Oxygen),
            Hunger: ToGauge(vit?.Hunger),
            Thirst: ToGauge(vit?.Thirst),
            BodyTemperatureC: ToGauge(vit?.BodyTemperature),
            HeartRateBpm: vit is not null ? vit.HeartRate : null,
            GravityG: vit is not null ? vit.Gravity : null,
            PressureAtm: vit is not null ? vit.Pressure : null,
            IntoxicationLevel: vit is not null ? vit.IntoxicationLevel : null,
            ExternalTemperatureC: env is not null ? env.ExternalTemperature : null,
            AmbientRadiationRate: env is not null ? env.AmbientRadiationRate : null,
            BreathableAtmosphere: env is not null ? env.BreathableAtmosphere : null,
            TrackedContractTitle: contract is not null ? NonEmptyOrNull(contract.Title) : null,
            TrackedContractObjective: contract?.CurrentObjective is not null ? NonEmptyOrNull(contract.CurrentObjective.Text) : null);
    }

    private static GaugeDto? ToGauge(Gauge? gauge)
        => gauge is null ? null : new GaugeDto(gauge.Current, gauge.Max);

    private static AvailabilityDto? ToAvailability(Availability? availability)
        => availability is null ? null : new AvailabilityDto(availability.Enabled, availability.Active);

    private static string? NonEmptyOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value;

    private static string MapGameState(GameState state) => state switch
    {
        GameState.FrontEnd => "FrontEnd",
        GameState.Loading => "Loading",
        GameState.InGame => "InGame",
        _ => "Unknown"
    };

    private static string MapVehicleType(VehicleType type) => type switch
    {
        VehicleType.Spaceship => "Spaceship",
        VehicleType.Ground => "Ground",
        VehicleType.Gravlev => "Gravlev",
        VehicleType.Boat => "Boat",
        _ => "Unknown"
    };

    private static string MapMasterMode(VehicleMasterMode mode) => mode switch
    {
        VehicleMasterMode.Navigation => "NAV",
        VehicleMasterMode.Scm => "SCM",
        VehicleMasterMode.Stealth => "Stealth",
        _ => "Unknown"
    };

    private static string MapDeployment(VehicleComponentDeploymentState state) => state switch
    {
        VehicleComponentDeploymentState.Retracted => "Retracted",
        VehicleComponentDeploymentState.Deploying => "Deploying",
        VehicleComponentDeploymentState.Deployed => "Deployed",
        VehicleComponentDeploymentState.Retracting => "Retracting",
        _ => "Unknown"
    };

    private static string MapDoorOpen(VehicleDoorState.Types.DoorOpenState state) => state switch
    {
        VehicleDoorState.Types.DoorOpenState.Opened => "Opened",
        VehicleDoorState.Types.DoorOpenState.Closed => "Closed",
        _ => "Unknown"
    };

    private static string MapDoorLock(VehicleDoorState.Types.DoorLockState state) => state switch
    {
        VehicleDoorState.Types.DoorLockState.Unlocked => "Unlocked",
        VehicleDoorState.Types.DoorLockState.Locked => "Locked",
        _ => "Unknown"
    };

    private static string MapAnnunciatorState(VehicleAnnunciator.Types.AnnunciatorState state) => state switch
    {
        VehicleAnnunciator.Types.AnnunciatorState.Nominal => "Nominal",
        VehicleAnnunciator.Types.AnnunciatorState.Off => "Off",
        VehicleAnnunciator.Types.AnnunciatorState.MinorFlashing => "MinorFlashing",
        VehicleAnnunciator.Types.AnnunciatorState.MinorOn => "MinorOn",
        VehicleAnnunciator.Types.AnnunciatorState.MajorFlashing => "MajorFlashing",
        VehicleAnnunciator.Types.AnnunciatorState.MajorOn => "MajorOn",
        _ => "Unknown"
    };

    private static string MapQuantumState(QuantumTravelState state) => state switch
    {
        QuantumTravelState.Off => "Off",
        QuantumTravelState.Idle => "Idle",
        QuantumTravelState.Aligning => "Aligning",
        QuantumTravelState.Traveling => "Traveling",
        QuantumTravelState.Cooldown => "Cooldown",
        _ => "Unknown"
    };

    private static string MapLocomotion(ActorLocomotionState state) => state switch
    {
        ActorLocomotionState.OnFoot => "OnFoot",
        ActorLocomotionState.Eva => "EVA",
        ActorLocomotionState.Seated => "Seated",
        _ => "Unknown"
    };

    private static string MapCrewRole(ActorCrewRole role) => role switch
    {
        ActorCrewRole.Pilot => "Pilot",
        ActorCrewRole.Gunner => "Gunner",
        ActorCrewRole.Crew => "Crew",
        _ => "Unknown"
    };

    private static string MapOperatorMode(ActorOperatorMode mode) => mode switch
    {
        ActorOperatorMode.Inactive => "Inactive",
        ActorOperatorMode.Flight => "Flight",
        ActorOperatorMode.Combat => "Combat",
        ActorOperatorMode.Turret => "Turret",
        ActorOperatorMode.Missile => "Missile",
        ActorOperatorMode.Scanning => "Scanning",
        ActorOperatorMode.Mining => "Mining",
        ActorOperatorMode.QuantumNavigation => "Quantum",
        ActorOperatorMode.Refuel => "Refuel",
        ActorOperatorMode.Salvage => "Salvage",
        _ => "Unknown"
    };
}
