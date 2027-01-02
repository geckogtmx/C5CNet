namespace C5CNet.Core.Telemetry;

public sealed record RoleDetectionResult(
    string Role,
    string Reason,
    bool IsInGame,
    bool IsManualOverride);

/// <summary>
/// Pure deterministic cockpit role detector (<c>FLT-07</c>, <c>ADR-020</c>).
/// Maps live Star Citizen Alpha 5.0 telemetry 1:1 onto the 5 Monitor 2 tabs/presets:
/// <see cref="OnFoot"/>, <see cref="Flight"/>, <see cref="Turret"/>, <see cref="Mining"/>, and <see cref="Salvage"/>.
/// Never sends <c>TriggerGameAction</c> calls; drives Monitor 2 display layout selection only.
/// </summary>
public static class RoleModeDetector
{
    public const string OnFoot = "On Foot";
    public const string Flight = "Flight";
    public const string Turret = "Turret";
    public const string Mining = "Mining";
    public const string Salvage = "Salvage";

    private static readonly IReadOnlyList<string> SupportedRoles =
    [
        OnFoot,
        Flight,
        Turret,
        Mining,
        Salvage
    ];

    public static string Detect(TelemetryFrame? frame, string? manualOverride = null)
        => DetectDetailed(frame, manualOverride).Role;

    public static RoleDetectionResult DetectDetailed(TelemetryFrame? frame, string? manualOverride = null)
    {
        if (!string.IsNullOrWhiteSpace(manualOverride) &&
            SupportedRoles.FirstOrDefault(r => string.Equals(r, manualOverride.Trim(), StringComparison.OrdinalIgnoreCase)) is { } matchedOverride)
        {
            return new RoleDetectionResult(
                Role: matchedOverride,
                Reason: "Manual role override",
                IsInGame: string.Equals(frame?.Game?.State, "InGame", StringComparison.OrdinalIgnoreCase),
                IsManualOverride: true);
        }

        if (frame is null)
        {
            return new RoleDetectionResult(Flight, "No telemetry frame", IsInGame: false, IsManualOverride: false);
        }

        var isInGame = frame.Game is null || string.Equals(frame.Game.State, "InGame", StringComparison.OrdinalIgnoreCase);
        if (!isInGame)
        {
            return new RoleDetectionResult(
                Flight,
                $"Game state is {frame.Game!.State}",
                IsInGame: false,
                IsManualOverride: false);
        }

        var actor = frame.Actor;
        var flight = frame.Flight;

        // 1. Mining & Salvage operator modes take priority over turret/seat checks
        //    so multi-crew mining turrets (e.g. MOLE) and salvage stations map accurately.
        if (string.Equals(actor?.OperatorMode, "Mining", StringComparison.OrdinalIgnoreCase))
        {
            return new RoleDetectionResult(Mining, "Mining operator mode active", IsInGame: true, IsManualOverride: false);
        }

        if (string.Equals(actor?.OperatorMode, "Salvage", StringComparison.OrdinalIgnoreCase))
        {
            return new RoleDetectionResult(Salvage, "Salvage operator mode active", IsInGame: true, IsManualOverride: false);
        }

        // 2. Actual gunnery turret operation only — do NOT classify Captain / Co-Pilot / MFD
        //    stations (CrewRole == "Crew") as Turret.
        if (frame.Turret is not null ||
            string.Equals(actor?.OperatorMode, "Turret", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actor?.CrewRole, "Gunner", StringComparison.OrdinalIgnoreCase))
        {
            return new RoleDetectionResult(Turret, "Manned turret or gunner seat active", IsInGame: true, IsManualOverride: false);
        }

        // 3. On Foot / EVA when not controlling a vehicle.
        if (flight is null &&
            (string.Equals(actor?.Locomotion, "OnFoot", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(actor?.Locomotion, "EVA", StringComparison.OrdinalIgnoreCase)))
        {
            return new RoleDetectionResult(OnFoot, $"Actor locomotion is {actor!.Locomotion}", IsInGame: true, IsManualOverride: false);
        }

        // 4. Pilot seats (including SCM Gunnery/Combat, Missile, NAV, Quantum, Scanning)
        //    and Captain / Co-Pilot / Crew MFD stations all map to Flight.
        if (flight is not null ||
            string.Equals(actor?.CrewRole, "Pilot", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actor?.CrewRole, "Crew", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actor?.Locomotion, "Seated", StringComparison.OrdinalIgnoreCase))
        {
            return new RoleDetectionResult(Flight, "Vehicle pilot or bridge/captain seat active", IsInGame: true, IsManualOverride: false);
        }

        return new RoleDetectionResult(Flight, "Default fallback role", IsInGame: true, IsManualOverride: false);
    }
}
