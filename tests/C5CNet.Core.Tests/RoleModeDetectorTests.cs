using C5CNet.Core.Telemetry;
using Sc.Game.Telemetry.V1;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class RoleModeDetectorTests
{
    [Fact]
    public void Detect_TransitionsAcrossOnFootFlightCombatAndTurret()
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

        var flightPilot = TelemetryFrameMapper.Map(new TelemetryStreamResponse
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
        Assert.Equal(RoleModeDetector.FlightPilot, RoleModeDetector.Detect(flightPilot));

        var combat = TelemetryFrameMapper.Map(new TelemetryStreamResponse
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
        Assert.Equal(RoleModeDetector.CombatSecurityEscort, RoleModeDetector.Detect(combat));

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
        Assert.Equal(RoleModeDetector.TurretCrew, RoleModeDetector.Detect(turret));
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
        Assert.Equal(RoleModeDetector.FlightPilot, fallback.Role);

        var overridden = RoleModeDetector.DetectDetailed(frontEnd, manualOverride: RoleModeDetector.Hauling);
        Assert.True(overridden.IsManualOverride);
        Assert.Equal(RoleModeDetector.Hauling, overridden.Role);
    }

    [Fact]
    public void Detect_DetectsMiningAndSalvageOperatorModes()
    {
        var mining = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.InGame },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    Locomotion = ActorLocomotionState.Seated,
                    CrewRole = ActorCrewRole.Pilot,
                    OperatorMode = ActorOperatorMode.Mining
                }
            }
        });
        Assert.Equal(RoleModeDetector.Mining, RoleModeDetector.Detect(mining));

        var salvage = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Game = new GameFrame { State = GameState.InGame },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    Locomotion = ActorLocomotionState.Seated,
                    CrewRole = ActorCrewRole.Pilot,
                    OperatorMode = ActorOperatorMode.Salvage
                }
            }
        });
        Assert.Equal(RoleModeDetector.Salvage, RoleModeDetector.Detect(salvage));
    }
}
