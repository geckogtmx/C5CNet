using C5CNet.Core.Telemetry;
using Sc.Game.Telemetry.V1;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class RoleModeDetectorTests
{
    [Fact]
    public void Detect_TransitionsAcrossOnFootFlightTurretMiningAndSalvage()
    {
        var onFoot = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.InGame },
            Actor = new ActorFrame
            {
                State = new ActorState { Locomotion = ActorLocomotionState.OnFoot }
            }
        });
        Assert.Equal(RoleModeDetector.OnFoot, RoleModeDetector.Detect(onFoot));

        var flightNav = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.InGame },
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Cutlass Black",
                    ClassName = "DRAK_Cutlass_Black",
                    Type = VehicleType.Spaceship,
                    MasterMode = new VehicleMasterModeState { Mode = VehicleMasterMode.Navigation }
                }
            },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    Locomotion = ActorLocomotionState.Seated,
                    CrewRole = ActorCrewRole.Pilot,
                    OperatorMode = ActorOperatorMode.Flight
                }
            }
        });
        Assert.Equal(RoleModeDetector.Flight, RoleModeDetector.Detect(flightNav));

        // Live Star Citizen Alpha 5.0 reports OperatorMode.Combat by default while in SCM Gunnery in the pilot seat.
        var flightScmGunnery = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.InGame },
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Gladius",
                    ClassName = "AEGS_Gladius",
                    Type = VehicleType.Spaceship,
                    MasterMode = new VehicleMasterModeState { Mode = VehicleMasterMode.Scm }
                }
            },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    Locomotion = ActorLocomotionState.Seated,
                    CrewRole = ActorCrewRole.Pilot,
                    OperatorMode = ActorOperatorMode.Combat
                }
            }
        });
        Assert.Equal(RoleModeDetector.Flight, RoleModeDetector.Detect(flightScmGunnery));

        var turret = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.InGame },
            Turret = new TurretFrame { LightAmplification = false },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    Locomotion = ActorLocomotionState.Seated,
                    CrewRole = ActorCrewRole.Gunner,
                    OperatorMode = ActorOperatorMode.Turret
                }
            }
        });
        Assert.Equal(RoleModeDetector.Turret, RoleModeDetector.Detect(turret));
    }

    [Fact]
    public void Detect_CaptainCrewMfdSeatMapsToFlight_NotTurret()
    {
        var captainSeat = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.InGame },
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "RSI Polaris",
                    ClassName = "RSI_Polaris",
                    Type = VehicleType.Spaceship
                }
            },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    Locomotion = ActorLocomotionState.Seated,
                    CrewRole = ActorCrewRole.Crew,
                    SeatName = "Captain Seat"
                }
            }
        });

        Assert.Equal(RoleModeDetector.Flight, RoleModeDetector.Detect(captainSeat));
    }

    [Fact]
    public void Detect_MiningAndSalvageOperatorModesTakePriorityOverTurretSeat()
    {
        var moleMiningTurret = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.InGame },
            Turret = new TurretFrame { LightAmplification = false },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    Locomotion = ActorLocomotionState.Seated,
                    CrewRole = ActorCrewRole.Gunner,
                    OperatorMode = ActorOperatorMode.Mining
                }
            }
        });
        Assert.Equal(RoleModeDetector.Mining, RoleModeDetector.Detect(moleMiningTurret));

        var reclaimerSalvageTurret = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.InGame },
            Turret = new TurretFrame { LightAmplification = false },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    Locomotion = ActorLocomotionState.Seated,
                    CrewRole = ActorCrewRole.Gunner,
                    OperatorMode = ActorOperatorMode.Salvage
                }
            }
        });
        Assert.Equal(RoleModeDetector.Salvage, RoleModeDetector.Detect(reclaimerSalvageTurret));
    }

    [Fact]
    public void Detect_HandlesNonInGameFallbackAndManualOverride()
    {
        var frontEnd = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.FrontEnd },
            Actor = new ActorFrame
            {
                State = new ActorState { Locomotion = ActorLocomotionState.OnFoot }
            }
        });

        var fallback = RoleModeDetector.DetectDetailed(frontEnd);
        Assert.False(fallback.IsInGame);
        Assert.False(fallback.IsManualOverride);
        Assert.Equal(RoleModeDetector.Flight, fallback.Role);

        var overridden = RoleModeDetector.DetectDetailed(frontEnd, manualOverride: RoleModeDetector.Mining);
        Assert.True(overridden.IsManualOverride);
        Assert.Equal(RoleModeDetector.Mining, overridden.Role);
    }
}
