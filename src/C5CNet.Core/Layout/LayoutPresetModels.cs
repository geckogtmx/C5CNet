using System.Text.Json.Serialization;

namespace C5CNet.Core.Layout;

/// <summary>
/// Snap-grid widget size tier (<c>ADR-016</c>).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WidgetSize
{
    S = 0,
    M = 1,
    L = 2
}

/// <summary>
/// Placement and size of a widget inside a snap-grid layout preset.
/// </summary>
public sealed record LayoutWidgetPlacement(
    string WidgetId,
    bool Visible,
    WidgetSize Size,
    int Order);

/// <summary>
/// Cockpit layout preset definition (<c>CTRL-05</c>, <c>ADR-016</c>).
/// </summary>
public sealed record LayoutPreset(
    string Id,
    string Name,
    string RoleKey,
    string Tab,
    IReadOnlyList<LayoutWidgetPlacement> Widgets,
    bool IsSuggested = false,
    string? SourceSuggestedId = null);

/// <summary>
/// Persisted container for user-customized preset memories (<c>presets.json</c>).
/// </summary>
public sealed record UserPresetCollection(
    int SchemaVersion,
    IReadOnlyList<LayoutPreset> Presets);

/// <summary>
/// Validation outcome for <see cref="PresetStore.ImportPresetJson"/>.
/// </summary>
public sealed record PresetImportResult(
    bool Succeeded,
    LayoutPreset? Preset = null,
    string? Error = null);
