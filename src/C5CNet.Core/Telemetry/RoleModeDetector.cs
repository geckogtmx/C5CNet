namespace C5CNet.Core.Telemetry;

public sealed record RoleDetectionResult(
    string Role,
    string Reason,
    bool IsInGame,
    bool IsManualOverride);

/// <summary>
/// Pure deterministic cockpit role detector (<c>FLT-07</c>).
/// Never sends <c>TriggerGameAction</c> calls; drives Monitor 2 display layout selection only.
/// </summary>
public static class RoleModeDetector
{
    public const string OnFoot = "On-Foot";
    public const string FlightPilot = "Flight / Pilot";
    public const string CombatSecurityEscort = "Combat / Security / Escort";
    public const string TurretCrew = "Turret / Crew";
    public const string Mining = "Mining";
    public const string Salvage = "Salvage";
    public const string Hauling = "Hauling";

    private static readonly IReadOnlyList<string> SupportedRoles =
    [
        OnFoot,
        FlightPilot,
        CombatSecurityEscort,
        TurretCrew,
        Mining,
        Salvage,
        Hauling
    ];

    public static string Detect(TelemetryFrame? frame, string? manualOverride = null)
        => DetectDetailed(frame, manualOverride).Role;

    public static RoleDetectionResult DetectDetailed(TelemetryFrame? frame, string? manualOverride = null)
    {
        if (!string.IsNullOrWhiteSpace(manualOverride) &&
            SupportedRoles.FirstOrDefault(r => string.Equals(r, manualOverride, StringComparison.OrdinalIgnoreCase)) is { } matchedOverride)
        {
            return new RoleDetectionResult(
                Role: matchedOverride,
                Reason: "Manual role override",
                IsInGame: string.Equals(frame?.Game?.State, "InGame", StringComparison.OrdinalIgnoreCase),
                IsManualOverride: true);
        }

        if (frame is null)
        {
            return new RoleDetectionResult(FlightPilot, "No telemetry frame", IsInGame: false, IsManualOverride: false);
        }

        var isInGame = frame.Game is null || string.Equals(frame.Game.State, "InGame", StringComparison.OrdinalIgnoreCase);
        if (!isInGame)
        {
            return new RoleDetectionResult(
                FlightPilot,
                $"Game state is {frame.Game!.State}",
                IsInGame: false,
                IsManualOverride: false);
        }

        var actor = frame.Actor;
        var flight = frame.Flight;

        if (frame.Turret is not null ||
            string.Equals(actor?.OperatorMode, "Turret", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actor?.CrewRole, "Gunner", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actor?.CrewRole, "Crew", StringComparison.OrdinalIgnoreCase))
        {
            return new RoleDetectionResult(TurretCrew, "Manned turret or crew station active", IsInGame: true, IsManualOverride: false);
        }

        if (string.Equals(actor?.OperatorMode, "Mining", StringComparison.OrdinalIgnoreCase))
        {
            return new RoleDetectionResult(Mining, "Mining operator mode active", IsInGame: true, IsManualOverride: false);
        }

        if (string.Equals(actor?.OperatorMode, "Salvage", StringComparison.OrdinalIgnoreCase))
        {
            return new RoleDetectionResult(Salvage, "Salvage operator mode active", IsInGame: true, IsManualOverride: false);
        }

        if (flight is null &&
            (string.Equals(actor?.Locomotion, "OnFoot", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(actor?.Locomotion, "EVA", StringComparison.OrdinalIgnoreCase)))
        {
            return new RoleDetectionResult(OnFoot, $"Actor locomotion is {actor!.Locomotion}", IsInGame: true, IsManualOverride: false);
        }

        if (string.Equals(actor?.OperatorMode, "Combat", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actor?.OperatorMode, "Missile", StringComparison.OrdinalIgnoreCase) ||
            (flight is not null && string.Equals(flight.MasterMode, "SCM", StringComparison.OrdinalIgnoreCase)) ||
            (flight?.Annunciators is { } ann &&
             (ann.Hit is "MajorOn" or "MajorFlashing" || ann.Misl is "MajorOn" or "MajorFlashing")))
        {
            return new RoleDetectionResult(CombatSecurityEscort, "SCM or combat/missile mode active", IsInGame: true, IsManualOverride: false);
        }

        if (flight is not null ||
            string.Equals(actor?.CrewRole, "Pilot", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actor?.Locomotion, "Seated", StringComparison.OrdinalIgnoreCase))
        {
            return new RoleDetectionResult(FlightPilot, "Vehicle pilot flight active", IsInGame: true, IsManualOverride: false);
        }

        return new RoleDetectionResult(FlightPilot, "Default fallback role", IsInGame: true, IsManualOverride: false);
    }
}
