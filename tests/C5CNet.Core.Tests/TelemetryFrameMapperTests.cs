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

        Assert.Equal(DateTimeOffset.UnixEpoch, frame.ReceivedAtUtc);
        Assert.Null(frame.Sequence);
        Assert.Null(frame.GameTimeUnixMs);
        Assert.Null(frame.Game);
        Assert.Null(frame.Diagnostics);
        Assert.Null(frame.Flight);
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
}
