using C5CNet.Core.Telemetry;

namespace C5CNet.Core.Layout;

/// <summary>
/// Immutable factory Suggested Presets (<c>ADR-016</c>).
/// Never mutated or overwritten by user customizations in <c>presets.json</c>.
/// </summary>
public static class SuggestedPresets
{
    public const string OnFootId = "suggested-on-foot";
    public const string FlightPilotId = "suggested-flight-pilot";
    public const string CombatSecurityEscortId = "suggested-combat-security-escort";
    public const string TurretCrewId = "suggested-turret-crew";
    public const string MiningId = "suggested-mining";
    public const string SalvageId = "suggested-salvage";
    public const string HaulingId = "suggested-hauling";
    public const string MinimalId = "suggested-minimal";

    private static readonly IReadOnlyList<LayoutPreset> AllPresets = Array.AsReadOnly(
    [
        CreatePreset(
            id: OnFootId,
            name: RoleModeDetector.OnFoot,
            roleKey: RoleModeDetector.OnFoot,
            tab: "onfoot",
            widgets:
            [
                new("onfoot-vitals", true, WidgetSize.L, 0),
                new("onfoot-environment", true, WidgetSize.M, 1),
                new("onfoot-location-wallet", true, WidgetSize.M, 2),
                new("onfoot-contract", true, WidgetSize.M, 3),
                new("onfoot-actions", true, WidgetSize.M, 4)
            ]),
        CreatePreset(
            id: FlightPilotId,
            name: RoleModeDetector.FlightPilot,
            roleKey: RoleModeDetector.FlightPilot,
            tab: "flight",
            widgets:
            [
                new("flight-attitude-bar", true, WidgetSize.L, 0),
                new("flight-shields-hull", true, WidgetSize.M, 1),
                new("flight-fuel-propulsion", true, WidgetSize.M, 2),
                new("flight-ifcs-toggles", true, WidgetSize.M, 3),
                new("flight-annunciators", true, WidgetSize.L, 4),
                new("flight-qt-nav", true, WidgetSize.M, 5),
                new("flight-actions", true, WidgetSize.M, 6)
            ]),
        CreatePreset(
            id: CombatSecurityEscortId,
            name: RoleModeDetector.CombatSecurityEscort,
            roleKey: RoleModeDetector.CombatSecurityEscort,
            tab: "systems",
            widgets:
            [
                new("systems-shields-arcs", true, WidgetSize.L, 0),
                new("systems-countermeasures", true, WidgetSize.M, 1),
                new("systems-weapons-list", true, WidgetSize.L, 2),
                new("systems-weapon-toggles", true, WidgetSize.M, 3),
                new("flight-annunciators", true, WidgetSize.L, 4),
                new("systems-power-distributor", true, WidgetSize.M, 5),
                new("flight-attitude-bar", true, WidgetSize.M, 6)
            ]),
        CreatePreset(
            id: TurretCrewId,
            name: RoleModeDetector.TurretCrew,
            roleKey: RoleModeDetector.TurretCrew,
            tab: "turret",
            widgets:
            [
                new("turret-station-hud", true, WidgetSize.L, 0),
                new("turret-weapons-readiness", true, WidgetSize.M, 1),
                new("turret-countermeasures", true, WidgetSize.M, 2),
                new("turret-light-amp", true, WidgetSize.S, 3),
                new("flight-annunciators", true, WidgetSize.M, 4),
                new("systems-shields-arcs", true, WidgetSize.M, 5)
            ]),
        CreatePreset(
            id: MiningId,
            name: RoleModeDetector.Mining,
            roleKey: RoleModeDetector.Mining,
            tab: "systems",
            widgets:
            [
                new("flight-attitude-bar", true, WidgetSize.L, 0),
                new("systems-power-distributor", true, WidgetSize.M, 1),
                new("systems-shields-arcs", true, WidgetSize.M, 2),
                new("flight-fuel-propulsion", true, WidgetSize.M, 3),
                new("systems-doors-locks", true, WidgetSize.S, 4),
                new("flight-qt-nav", true, WidgetSize.M, 5)
            ]),
        CreatePreset(
            id: SalvageId,
            name: RoleModeDetector.Salvage,
            roleKey: RoleModeDetector.Salvage,
            tab: "systems",
            widgets:
            [
                new("flight-attitude-bar", true, WidgetSize.L, 0),
                new("systems-power-distributor", true, WidgetSize.M, 1),
                new("systems-shields-arcs", true, WidgetSize.M, 2),
                new("systems-doors-locks", true, WidgetSize.M, 3),
                new("flight-fuel-propulsion", true, WidgetSize.M, 4),
                new("flight-qt-nav", true, WidgetSize.M, 5)
            ]),
        CreatePreset(
            id: HaulingId,
            name: RoleModeDetector.Hauling,
            roleKey: RoleModeDetector.Hauling,
            tab: "flight",
            widgets:
            [
                new("flight-qt-nav", true, WidgetSize.L, 0),
                new("flight-fuel-propulsion", true, WidgetSize.M, 1),
                new("systems-doors-locks", true, WidgetSize.M, 2),
                new("systems-shields-arcs", true, WidgetSize.M, 3),
                new("flight-attitude-bar", true, WidgetSize.M, 4),
                new("onfoot-location-wallet", true, WidgetSize.S, 5)
            ]),
        CreatePreset(
            id: MinimalId,
            name: "Minimal",
            roleKey: "Minimal",
            tab: "flight",
            widgets:
            [
                new("flight-attitude-bar", true, WidgetSize.L, 0),
                new("flight-shields-hull", true, WidgetSize.M, 1),
                new("flight-annunciators", true, WidgetSize.S, 2)
            ])
    ]);

    public static IReadOnlyList<LayoutPreset> All => AllPresets;

    public static LayoutPreset? GetById(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return AllPresets.FirstOrDefault(p => string.Equals(p.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public static LayoutPreset? GetForRole(string? roleKey)
    {
        if (string.IsNullOrWhiteSpace(roleKey))
        {
            return null;
        }

        return AllPresets.FirstOrDefault(p => string.Equals(p.RoleKey, roleKey.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static LayoutPreset CreatePreset(
        string id,
        string name,
        string roleKey,
        string tab,
        LayoutWidgetPlacement[] widgets)
        => new(
            Id: id,
            Name: name,
            RoleKey: roleKey,
            Tab: tab,
            Widgets: Array.AsReadOnly(widgets),
            IsSuggested: true,
            SourceSuggestedId: id);
}
