using C5CNet.Core.Telemetry;

namespace C5CNet.Core.Layout;

/// <summary>
/// Immutable factory Suggested Presets (<c>ADR-016</c>, <c>ADR-020</c>).
/// Strictly 1:1 with the 5 Monitor 2 tabs and detected roles:
/// <c>On Foot</c>, <c>Flight</c>, <c>Turret</c>, <c>Mining</c>, and <c>Salvage</c>.
/// Never mutated or overwritten by user customizations in <c>presets.json</c>.
/// </summary>
public static class SuggestedPresets
{
    public const string OnFootId = "suggested-on-foot";
    public const string FlightId = "suggested-flight";
    public const string TurretId = "suggested-turret";
    public const string MiningId = "suggested-mining";
    public const string SalvageId = "suggested-salvage";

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
                new("onfoot-location-wallet", true, WidgetSize.M, 1),
                new("onfoot-contract", true, WidgetSize.M, 2),
                new("onfoot-environment", true, WidgetSize.M, 3),
                new("onfoot-actions", true, WidgetSize.L, 4)
            ]),
        CreatePreset(
            id: FlightId,
            name: RoleModeDetector.Flight,
            roleKey: RoleModeDetector.Flight,
            tab: "flight",
            widgets:
            [
                new("flight-shields-hull", true, WidgetSize.L, 0),
                new("flight-attitude-bar", true, WidgetSize.L, 1),
                new("flight-ifcs-toggles", true, WidgetSize.M, 2),
                new("flight-power-doors", true, WidgetSize.M, 3),
                new("flight-weapons-cm", true, WidgetSize.L, 4),
                new("flight-annunciators", true, WidgetSize.L, 5),
                new("flight-actions", true, WidgetSize.L, 6)
            ]),
        CreatePreset(
            id: TurretId,
            name: RoleModeDetector.Turret,
            roleKey: RoleModeDetector.Turret,
            tab: "turret",
            widgets:
            [
                new("turret-station-hud", true, WidgetSize.L, 0),
                new("turret-weapons-readiness", true, WidgetSize.M, 1),
                new("turret-gload-boost", true, WidgetSize.M, 2)
            ]),
        CreatePreset(
            id: MiningId,
            name: RoleModeDetector.Mining,
            roleKey: RoleModeDetector.Mining,
            tab: "mining",
            widgets:
            [
                new("mining-status", true, WidgetSize.L, 0),
                new("mining-flight-fuel", true, WidgetSize.M, 1),
                new("mining-shields-power", true, WidgetSize.M, 2),
                new("mining-actions", true, WidgetSize.L, 3)
            ]),
        CreatePreset(
            id: SalvageId,
            name: RoleModeDetector.Salvage,
            roleKey: RoleModeDetector.Salvage,
            tab: "salvage",
            widgets:
            [
                new("salvage-status", true, WidgetSize.L, 0),
                new("salvage-flight-fuel", true, WidgetSize.M, 1),
                new("salvage-shields-power", true, WidgetSize.M, 2),
                new("salvage-actions", true, WidgetSize.L, 3)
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
