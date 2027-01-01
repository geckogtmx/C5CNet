using C5CNet.Core.Telemetry;
using Sc.Game.Telemetry.V1;
using Xunit;

namespace C5CNet.Core.Tests;

public class TelemetryFrameMapperTests
{
    [Fact]
    public void EmptyResponse_MapsSectionsToNull_NeverInventsZeroes()
    {
        var raw = new TelemetryStreamResponse();
        var frame = TelemetryFrameMapper.Map(raw, DateTimeOffset.UnixEpoch);

        Assert.Equal("1.1.0", frame.SchemaVersion);
        Assert.Equal(DateTimeOffset.UnixEpoch, frame.ReceivedAtUtc);
        Assert.Null(frame.Sequence);
        Assert.Null(frame.GameTimeUnixMs);
        Assert.Null(frame.Game);
        Assert.Null(frame.Diagnostics);
        Assert.Null(frame.Flight);
        Assert.Null(frame.Weapons);
        Assert.Null(frame.Turret);
        Assert.Null(frame.Actor);
    }

    [Fact]
    public void PartialVehicle_MapsUnsetOptionalFieldsToNull()
    {
        var raw = new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 42, GameTimeUnixMs = 1_700_000_000_000 },
            Game = new GameFrame { State = GameState.InGame, MenuOpen = false, GameMode = "" },
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "RSI Aurora MR",
                    ClassName = "RSI_Aurora_MR",
                    Manufacturer = "",
                    Type = VehicleType.Spaceship,
                    Flight = new VehicleFlight
                    {
                        Instruments = new VehicleFlightInstruments
                        {
                            Speed = 125.5f,
                            Heading = 90f
                            // Altitude and QuantumFuel intentionally unset
                        }
                    }
                }
            }
        };

        var frame = TelemetryFrameMapper.Map(raw);

        Assert.Equal(42UL, frame.Sequence);
        Assert.NotNull(frame.Game);
        Assert.Equal("InGame", frame.Game!.State);
        Assert.Null(frame.Game.GameMode);
        Assert.Null(frame.Diagnostics);

        Assert.NotNull(frame.Flight);
        Assert.Equal("RSI Aurora MR", frame.Flight!.ShipName);
        Assert.Null(frame.Flight.Manufacturer);
        Assert.Equal(125.5f, frame.Flight.SpeedMps);
        Assert.Null(frame.Flight.AltitudeM);
        Assert.Null(frame.Flight.QuantumFuel);
        Assert.Null(frame.Flight.HullHealth);
        Assert.Null(frame.Flight.ShieldLevel);
        Assert.Null(frame.Flight.GearState);
    }

    [Fact]
    public void PopulatedFlightAndActor_MapsAllFieldsAccurately()
    {
        var raw = new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 99, GameTimeUnixMs = 123456 },
            Game = new GameFrame
            {
                State = GameState.InGame,
                GameMode = "SC_Default",
                Debug = new GameDebugInfo
                {
                    Fps = 60.2f,
                    FrameTimeMs = 16.6f,
                    Server = new ServerPerformance { Fps = 29.8f },
                    Network = new NetworkStats { PingMs = 34.0f, PacketLossPercent = 0.0f, BitsPerSecondIn = 12000 },
                    Vram = new VideoMemory { UsedMb = 7100, BudgetMb = 12000 },
                    ShardName = "us-east-01"
                }
            },
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Anvil Arrow",
                    ClassName = "ANVL_Arrow",
                    Manufacturer = "Anvil Aerospace",
                    Type = VehicleType.Spaceship,
                    LightsEnabled = true,
                    Health = 0.92f,
                    Shields = new VehicleShields { Level = 0.85f, Faces = { 0.9f, 0.8f } },
                    MasterMode = new VehicleMasterModeState { Mode = VehicleMasterMode.Scm, Spooled = true },
                    Doors = new VehicleDoorState
                    {
                        OpenState = VehicleDoorState.Types.DoorOpenState.Closed,
                        LockState = VehicleDoorState.Types.DoorLockState.Locked
                    },
                    Flight = new VehicleFlight
                    {
                        State = new VehicleFlightState
                        {
                            IsLanded = false,
                            Gear = VehicleComponentDeploymentState.Retracted
                        },
                        Settings = new VehicleFlightSettings
                        {
                            IfcsCoupled = new Availability { Enabled = true, Active = true },
                            IfcsSpeedLimiter = new Availability { Enabled = true, Active = false }
                        },
                        Instruments = new VehicleFlightInstruments
                        {
                            Speed = 240f,
                            Altitude = 1500f,
                            RadarAltitude = 420f,
                            VerticalSpeedIndicator = -5f,
                            Heading = 180f,
                            HydrogenFuel = 0.78f,
                            QuantumFuel = 0.64f,
                            GMeter = new Gauge { Current = 2.4f, Max = 6.1f },
                            Boost = new VehicleThrusterBoost { Engaged = true, Reserves = 0.55f, Critical = false }
                        }
                    }
                }
            },
            Actor = new ActorFrame
            {
                Vitals = new ActorVitals
                {
                    Health = new Gauge { Current = 100f, Max = 100f },
                    Oxygen = new Gauge { Current = 99f, Max = 100f },
                    HeartRate = 72f
                },
                Environment = new ActorEnvironment
                {
                    ExternalTemperature = -40f,
                    BreathableAtmosphere = false
                },
                State = new ActorState
                {
                    PlayerName = "CmdrGecko",
                    Locomotion = ActorLocomotionState.Seated,
                    CrewRole = ActorCrewRole.Pilot,
                    SeatName = "Pilot Seat",
                    OperatorMode = ActorOperatorMode.Flight,
                    UecBalance = 250000,
                    CrimeStat = 0,
                    Location = new ActorLocation
                    {
                        Hierarchy =
                        {
                            new LocationName { Id = "stanton", DisplayName = "Stanton" },
                            new LocationName { Id = "hurston", DisplayName = "Hurston" }
                        },
                        Jurisdiction = new LocationName { Id = "hd", DisplayName = "Hurston Dynamics" },
                        ArmisticeZone = true
                    },
                    TrackedContract = new ActorContract
                    {
                        Revision = 1,
                        Details = new ContractDetails
                        {
                            Title = "Bounty Assessment",
                            CurrentObjective = new ContractObjective { Text = "Neutralize target" }
                        }
                    }
                }
            }
        };

        var frame = TelemetryFrameMapper.Map(raw);

        Assert.NotNull(frame.Diagnostics);
        Assert.Equal(29.8f, frame.Diagnostics!.ServerFps);
        Assert.Equal("us-east-01", frame.Diagnostics.ShardName);

        Assert.NotNull(frame.Flight);
        Assert.Equal("SCM", frame.Flight!.MasterMode);
        Assert.Equal("Retracted", frame.Flight.GearState);
        Assert.Equal(2, frame.Flight.ShieldFaces!.Count);
        Assert.True(frame.Flight.Coupled!.Active);
        Assert.False(frame.Flight.SpeedLimiter!.Active);

        Assert.NotNull(frame.Actor);
        Assert.Equal("CmdrGecko", frame.Actor!.PlayerName);
        Assert.Equal("Pilot", frame.Actor.CrewRole);
        Assert.Equal(new[] { "Stanton", "Hurston" }, frame.Actor.LocationHierarchy);
        Assert.Equal("Hurston Dynamics", frame.Actor.Jurisdiction);
        Assert.Equal("Bounty Assessment", frame.Actor.TrackedContractTitle);
        Assert.Equal("Neutralize target", frame.Actor.TrackedContractObjective);
    }

    [Fact]
    public void ActorVitalsWithoutState_MapsVitalsInsteadOfNull()
    {
        var raw = new TelemetryStreamResponse
        {
            Actor = new ActorFrame
            {
                Vitals = new ActorVitals
                {
                    Health = new Gauge { Current = 87.5f, Max = 100f },
                    Oxygen = new Gauge { Current = 94f, Max = 100f },
                    HeartRate = 84f
                },
                Environment = new ActorEnvironment
                {
                    ExternalTemperature = -15.5f,
                    BreathableAtmosphere = true
                }
            }
        };

        var frame = TelemetryFrameMapper.Map(raw);

        Assert.NotNull(frame.Actor);
        Assert.Null(frame.Actor!.PlayerName);
        Assert.Null(frame.Actor.Locomotion);
        Assert.Null(frame.Actor.UecBalance);
        Assert.Null(frame.Actor.CrimeStat);
        Assert.Empty(frame.Actor.LocationHierarchy);
        Assert.Equal(87.5f, frame.Actor.Health!.Current);
        Assert.Equal(94f, frame.Actor.Oxygen!.Current);
        Assert.Equal(84f, frame.Actor.HeartRateBpm);
        Assert.Equal(-15.5f, frame.Actor.ExternalTemperatureC);
        Assert.True(frame.Actor.BreathableAtmosphere);
    }

    [Fact]
    public void TrackedContractCache_ReusesDetailsForSameRevision()
    {
        var cache = new TrackedContractCache();

        var frame1 = new TelemetryStreamResponse
        {
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    TrackedContract = new ActorContract
                    {
                        Revision = 7,
                        Details = new ContractDetails
                        {
                            Title = "ERT Bounty",
                            CurrentObjective = new ContractObjective { Text = "Eliminate Hammerhead" }
                        }
                    }
                }
            }
        };

        var frame2 = new TelemetryStreamResponse
        {
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    TrackedContract = new ActorContract
                    {
                        Revision = 7
                        // Details intentionally omitted on subsequent frame of same revision
                    }
                }
            }
        };

        var mapped1 = TelemetryFrameMapper.Map(frame1, contractCache: cache);
        var mapped2 = TelemetryFrameMapper.Map(frame2, contractCache: cache);

        Assert.Equal("ERT Bounty", mapped1.Actor!.TrackedContractTitle);
        Assert.Equal("Eliminate Hammerhead", mapped1.Actor.TrackedContractObjective);
        Assert.Equal("ERT Bounty", mapped2.Actor!.TrackedContractTitle);
        Assert.Equal("Eliminate Hammerhead", mapped2.Actor.TrackedContractObjective);
    }

    [Fact]
    public void TrackedContractCache_ClearsWhenContractRemovedOrReset()
    {
        var cache = new TrackedContractCache();

        var initial = new ActorContract
        {
            Revision = 3,
            Details = new ContractDetails
            {
                Title = "Box Delivery",
                CurrentObjective = new ContractObjective { Text = "Pick up package" }
            }
        };
        Assert.NotNull(cache.Resolve(initial));

        // Contract removed (tracked_contract == null) clears cache
        Assert.Null(cache.Resolve(null));
        Assert.Null(cache.Resolve(new ActorContract { Revision = 3 }));

        // Re-populate, then Reset() clears on disconnect
        Assert.NotNull(cache.Resolve(initial));
        cache.Reset();
        Assert.Null(cache.Resolve(new ActorContract { Revision = 3 }));
    }

    [Fact]
    public void Map_PopulatesWeaponsAnnunciatorsAndTurret()
    {
        var raw = new TelemetryStreamResponse
        {
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Aegis Gladius",
                    ClassName = "AEGS_Gladius",
                    Type = VehicleType.Spaceship,
                    Annunciators = new VehicleAnnunciator
                    {
                        Pwr = VehicleAnnunciator.Types.AnnunciatorState.Nominal,
                        Wpn = VehicleAnnunciator.Types.AnnunciatorState.Off,
                        Thr = VehicleAnnunciator.Types.AnnunciatorState.MinorFlashing,
                        Shld = VehicleAnnunciator.Types.AnnunciatorState.MinorOn,
                        Cool = VehicleAnnunciator.Types.AnnunciatorState.MajorFlashing,
                        Qdrv = VehicleAnnunciator.Types.AnnunciatorState.MajorOn,
                        Radr = VehicleAnnunciator.Types.AnnunciatorState.Nominal,
                        Prox = VehicleAnnunciator.Types.AnnunciatorState.MinorOn,
                        Hit = VehicleAnnunciator.Types.AnnunciatorState.MajorFlashing,
                        Misl = VehicleAnnunciator.Types.AnnunciatorState.MajorOn
                    }
                }
            },
            Weapons = new WeaponsFrame
            {
                PresetIndex = 1,
                PresetName = "All Lasers",
                Settings = new WeaponsSettings
                {
                    FallbackConvergenceDistance = true,
                    MagnifiedUi = true,
                    PrecisionLines = false,
                    StaggeredFire = true,
                    UseLagPips = true,
                    UseSinglePips = false,
                    UseFadingPips = true,
                    GimbalsLocked = false
                },
                Weapons =
                {
                    new WeaponState
                    {
                        Name = "CF-337 Panther Laser Repeater",
                        IsPowered = true,
                        ReadyToFire = true,
                        ContainedInPreset = true
                    },
                    new WeaponState
                    {
                        Name = "M5A Laser Cannon",
                        IsPowered = false,
                        ReadyToFire = false,
                        ContainedInPreset = false
                    }
                },
                Countermeasures =
                {
                    new Countermeasures
                    {
                        Type = Countermeasures.Types.CountermeasureType.Decoy,
                        Amount = 12
                    },
                    new Countermeasures
                    {
                        Type = Countermeasures.Types.CountermeasureType.Noise,
                        Amount = 4
                    }
                }
            },
            Turret = new TurretFrame
            {
                LightAmplification = true
            }
        };

        var frame = TelemetryFrameMapper.Map(raw);

        Assert.NotNull(frame.Flight?.Annunciators);
        var ann = frame.Flight!.Annunciators!;
        Assert.Equal("Nominal", ann.Pwr);
        Assert.Equal("Off", ann.Wpn);
        Assert.Equal("MinorFlashing", ann.Thr);
        Assert.Equal("MinorOn", ann.Shld);
        Assert.Equal("MajorFlashing", ann.Cool);
        Assert.Equal("MajorOn", ann.Qdrv);
        Assert.Equal("Nominal", ann.Radr);
        Assert.Equal("MinorOn", ann.Prox);
        Assert.Equal("MajorFlashing", ann.Hit);
        Assert.Equal("MajorOn", ann.Misl);

        Assert.NotNull(frame.Weapons);
        var wpn = frame.Weapons!;
        Assert.Equal(1U, wpn.PresetIndex);
        Assert.Equal("All Lasers", wpn.PresetName);
        Assert.NotNull(wpn.Settings);
        Assert.True(wpn.Settings!.FallbackConvergenceDistance);
        Assert.True(wpn.Settings.MagnifiedUi);
        Assert.False(wpn.Settings.PrecisionLines);
        Assert.True(wpn.Settings.StaggeredFire);
        Assert.True(wpn.Settings.UseLagPips);
        Assert.False(wpn.Settings.UseSinglePips);
        Assert.True(wpn.Settings.UseFadingPips);
        Assert.False(wpn.Settings.GimbalsLocked);
        Assert.Equal(2, wpn.Weapons.Count);
        Assert.Equal("CF-337 Panther Laser Repeater", wpn.Weapons[0].Name);
        Assert.True(wpn.Weapons[0].IsPowered);
        Assert.True(wpn.Weapons[0].ReadyToFire);
        Assert.True(wpn.Weapons[0].ContainedInPreset);
        Assert.False(wpn.Weapons[1].IsPowered);
        Assert.Equal(12U, wpn.DecoyCount);
        Assert.Equal(4U, wpn.NoiseCount);

        Assert.NotNull(frame.Turret);
        Assert.True(frame.Turret!.LightAmplification);
    }

    [Fact]
    public void Map_LeavesAbsentWeaponsAndTurretNull()
    {
        var raw = new TelemetryStreamResponse
        {
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Origin 300i",
                    ClassName = "ORIG_300i",
                    Type = VehicleType.Spaceship
                }
            },
            Weapons = new WeaponsFrame
            {
                PresetIndex = 0,
                PresetName = "",
                Countermeasures =
                {
                    new Countermeasures
                    {
                        Type = Countermeasures.Types.CountermeasureType.Decoy,
                        Amount = 8
                    }
                }
            }
        };

        var frame = TelemetryFrameMapper.Map(raw);

        Assert.NotNull(frame.Flight);
        Assert.Null(frame.Flight!.Annunciators);
        Assert.Null(frame.Flight.TransformationState);
        Assert.Null(frame.Flight.IfcsGravityCompensation);
        Assert.Null(frame.Flight.FlightLightAmplification);
        Assert.Null(frame.Turret);

        Assert.NotNull(frame.Weapons);
        Assert.Null(frame.Weapons!.Settings);
        Assert.Null(frame.Weapons.PresetName);
        Assert.Empty(frame.Weapons.Weapons);
        Assert.Equal(8U, frame.Weapons.DecoyCount);
        Assert.Null(frame.Weapons.NoiseCount);

        var noWeaponsFrame = TelemetryFrameMapper.Map(new TelemetryStreamResponse());
        Assert.Null(noWeaponsFrame.Weapons);
        Assert.Null(noWeaponsFrame.Turret);
    }

    [Fact]
    public void Map_PreservesRemainingFlightSettings()
    {
        var raw = new TelemetryStreamResponse
        {
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "RSI Scorpius",
                    ClassName = "RSI_Scorpius",
                    Type = VehicleType.Spaceship,
                    Flight = new VehicleFlight
                    {
                        State = new VehicleFlightState
                        {
                            IsLanded = false,
                            Transformation = VehicleComponentDeploymentState.Deployed
                        },
                        Settings = new VehicleFlightSettings
                        {
                            IfcsGravityCompensation = new Availability { Enabled = true, Active = true },
                            IfcsProximityAssist = new Availability { Enabled = true, Active = false },
                            IfcsProximityAssistLanding = new Availability { Enabled = false, Active = false },
                            IfcsStability = new Availability { Enabled = true, Active = true },
                            IfcsCore = new Availability { Enabled = true, Active = true },
                            IfcsWindCompensation = new Availability { Enabled = true, Active = false },
                            IfcsCommandBehaviour = new Availability { Enabled = false, Active = false },
                            IfcsSpacebreakEnablesBoost = true,
                            AdvancedHudEnabledScm = true,
                            AdvancedHudEnabledNav = false,
                            AdvancedHudLabels = true,
                            CoursePrediction = true,
                            IfcsGSafeDisabledByBoost = true,
                            FlightLightAmplification = true
                        }
                    }
                }
            }
        };

        var frame = TelemetryFrameMapper.Map(raw);
        var flight = frame.Flight;
        Assert.NotNull(flight);
        Assert.Equal("Deployed", flight!.TransformationState);

        Assert.True(flight.IfcsGravityCompensation!.Enabled);
        Assert.True(flight.IfcsGravityCompensation.Active);
        Assert.True(flight.IfcsProximityAssist!.Enabled);
        Assert.False(flight.IfcsProximityAssist.Active);
        Assert.False(flight.IfcsProximityAssistLanding!.Enabled);
        Assert.True(flight.IfcsStability!.Active);
        Assert.True(flight.IfcsCore!.Active);
        Assert.True(flight.IfcsWindCompensation!.Enabled);
        Assert.False(flight.IfcsWindCompensation.Active);
        Assert.False(flight.IfcsCommandBehaviour!.Enabled);

        Assert.True(flight.IfcsSpacebreakEnablesBoost);
        Assert.True(flight.AdvancedHudEnabledScm);
        Assert.False(flight.AdvancedHudEnabledNav);
        Assert.True(flight.AdvancedHudLabels);
        Assert.True(flight.CoursePrediction);
        Assert.True(flight.IfcsGSafeDisabledByBoost);
        Assert.True(flight.FlightLightAmplification);
    }
}
