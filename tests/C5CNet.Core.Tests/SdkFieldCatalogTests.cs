using C5CNet.Core.Catalog;
using C5CNet.Core.Telemetry;
using Sc.Game.Telemetry.V1;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class SdkFieldCatalogTests
{
    private readonly SdkFieldCatalog _catalog = SdkFieldCatalog.Default;

    [Fact]
    public void Catalog_ContainsCoreFieldsWithExpectedUnitsAndCadence()
    {
        var speed = _catalog.GetById("speed");
        Assert.NotNull(speed);
        Assert.Equal("km/h", speed!.Unit);
        Assert.Equal(3.6, speed.TransformMultiplier);
        Assert.Equal(CadenceTier.Fast20Hz, speed.CadenceTier);

        var pressure = _catalog.GetById("pressure");
        Assert.NotNull(pressure);
        Assert.Equal("hPa", pressure!.Unit);
        Assert.Equal(1013.25, pressure.TransformMultiplier);
        Assert.Equal(CadenceTier.Slow4Hz, pressure.CadenceTier);

        var uec = _catalog.GetById("uec");
        Assert.NotNull(uec);
        Assert.Equal("---", uec!.ZeroSentinel);
        Assert.Equal(CadenceTier.Slow4Hz, uec.CadenceTier);

        var lightAmp = _catalog.GetById("light_amp");
        Assert.NotNull(lightAmp);
        Assert.Equal("v_light_amplification_toggle", lightAmp!.ToggleActionName);
    }

    [Fact]
    public void Evaluate_SpeedTransformsMpsToKmh_AndAltSummarizesAbove10k()
    {
        var frame = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Arrow",
                    ClassName = "ANVL_Arrow",
                    Type = VehicleType.Spaceship,
                    Flight = new VehicleFlight
                    {
                        Instruments = new VehicleFlightInstruments
                        {
                            Speed = 60f,
                            Altitude = 17_500f,
                            RadarAltitude = 1_500_000f,
                            VerticalSpeedIndicator = 0.02f
                        }
                    }
                }
            }
        });

        var speed = _catalog.Evaluate("speed", frame);
        Assert.True(speed.IsAvailable);
        Assert.Equal("216.0", speed.FormattedValue);
        Assert.Equal("216.0 km/h", speed.DisplayText);

        var alt = _catalog.Evaluate("alt", frame);
        Assert.True(alt.IsAvailable);
        Assert.Equal("17.5k", alt.FormattedValue);
        Assert.Equal("17.5k m", alt.DisplayText);

        var radarAlt = _catalog.Evaluate("radar_alt", frame);
        Assert.False(radarAlt.IsAvailable);
        Assert.Equal("—", radarAlt.DisplayText);

        var vsi = _catalog.Evaluate("vsi", frame);
        Assert.Equal("0.0", vsi.FormattedValue);
    }

    [Fact]
    public void Evaluate_UecZeroUsesSentinel_AndCrimeStatZeroRendersZero()
    {
        var frame = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    UecBalance = 0,
                    CrimeStat = 0
                },
                Vitals = new ActorVitals
                {
                    Pressure = 1.0f,
                    Oxygen = new Gauge { Current = 0.88f, Max = 1.0f },
                    IntoxicationLevel = 2
                }
            }
        });

        var uec = _catalog.Evaluate("uec", frame);
        Assert.False(uec.IsAvailable);
        Assert.Equal("---", uec.DisplayText);

        var cs = _catalog.Evaluate("crime_stat", frame);
        Assert.True(cs.IsAvailable);
        Assert.Equal("0", cs.DisplayText);

        var pressure = _catalog.Evaluate("pressure", frame);
        Assert.Equal("1013 hPa", pressure.DisplayText);

        var oxygen = _catalog.Evaluate("oxygen", frame);
        Assert.Equal("88%", oxygen.DisplayText);
        Assert.Equal(0.88d, oxygen.NormalizedRatio!.Value, precision: 3);

        var intox = _catalog.Evaluate("intoxication", frame);
        Assert.Equal("INTOXICATED", intox.DisplayText);
    }

    [Fact]
    public void Evaluate_InvertedToggles_InvertIfcsCoupledAndWpnGimbal()
    {
        var frame = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Gladius",
                    ClassName = "AEGS_Gladius",
                    Type = VehicleType.Spaceship,
                    Flight = new VehicleFlight
                    {
                        Settings = new VehicleFlightSettings
                        {
                            // Coupled active = true => Decoupled toggle is OFF
                            IfcsCoupled = new Availability { Enabled = true, Active = true },
                            IfcsEsp = new Availability { Enabled = true, Active = true },
                            IfcsProximityAssistLanding = new Availability { Enabled = false, Active = false }
                        }
                    }
                }
            },
            Weapons = new WeaponsFrame
            {
                Settings = new WeaponsSettings
                {
                    // Gimbals locked = false => Gimbals toggle is ON
                    GimbalsLocked = false
                }
            }
        });

        var decoupled = _catalog.Evaluate("ifcs_coupled", frame);
        Assert.True(decoupled.IsAvailable);
        Assert.True(decoupled.InvertToggle);
        Assert.Equal("v_ifcs_vector_decoupling_toggle", decoupled.ToggleActionName);
        Assert.False(decoupled.IsActive);
        Assert.Equal("OFF", decoupled.DisplayText);

        var esp = _catalog.Evaluate("ifcs_esp", frame);
        Assert.True(esp.IsActive);
        Assert.Equal("ON", esp.DisplayText);

        var proxLnd = _catalog.Evaluate("ifcs_prox_assist_landing", frame);
        Assert.False(proxLnd.IsAvailable);
        Assert.Equal("N/A", proxLnd.DisplayText);

        var gimbal = _catalog.Evaluate("wpn_gimbal", frame);
        Assert.True(gimbal.IsAvailable);
        Assert.True(gimbal.InvertToggle);
        Assert.True(gimbal.IsActive);
        Assert.Equal("ON", gimbal.DisplayText);
    }

    [Fact]
    public void Evaluate_ShieldsMissingFacesReturnNa_AndAbsentFrameReturnsNa()
    {
        var twoFaceShip = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Aurora",
                    ClassName = "RSI_Aurora_MR",
                    Type = VehicleType.Spaceship,
                    Shields = new VehicleShields
                    {
                        Level = 0.75f,
                        Faces = { 0.80f, 0.70f }
                    }
                }
            }
        });

        Assert.Equal("80%", _catalog.Evaluate("shield_front", twoFaceShip).DisplayText);
        Assert.Equal("70%", _catalog.Evaluate("shield_back", twoFaceShip).DisplayText);
        Assert.False(_catalog.Evaluate("shield_left", twoFaceShip).IsAvailable);
        Assert.Equal("N/A", _catalog.Evaluate("shield_left", twoFaceShip).DisplayText);
        Assert.Equal("N/A", _catalog.Evaluate("shield_right", twoFaceShip).DisplayText);
        Assert.Equal("N/A", _catalog.Evaluate("speed", null).DisplayText);
    }

    [Fact]
    public void Evaluate_CrossFrameLightAmp_AndQuantumSummariesWork()
    {
        var turretFrame = TelemetryFrameMapper.Map(new TelemetryStreamResponse
        {
            Turret = new TurretFrame { LightAmplification = true },
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Hammerhead",
                    ClassName = "AEGS_Hammerhead",
                    Type = VehicleType.Spaceship,
                    QuantumTravel = new VehicleQuantumTravel
                    {
                        State = QuantumTravelState.Traveling,
                        EtaSeconds = 75f,
                        RemainingDistanceM = 12_345_678_900d
                    }
                }
            }
        });

        var lamp = _catalog.Evaluate("light_amp", turretFrame);
        Assert.True(lamp.IsAvailable);
        Assert.True(lamp.IsActive);

        var eta = _catalog.Evaluate("qt_eta", turretFrame);
        Assert.Equal("1:15", eta.DisplayText);

        var dist = _catalog.Evaluate("qt_dist", turretFrame);
        Assert.Equal("12.35 Gm", dist.DisplayText);
    }
}
