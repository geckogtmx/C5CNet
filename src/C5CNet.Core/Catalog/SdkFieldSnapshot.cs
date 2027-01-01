namespace C5CNet.Core.Catalog;

/// <summary>
/// Evaluated, formatted state of a catalog field for a single <see cref="Telemetry.TelemetryFrame"/>.
/// </summary>
public sealed record SdkFieldSnapshot(
    string FieldId,
    string Label,
    string LongLabel,
    string? Unit,
    SdkFieldKind Kind,
    CadenceTier CadenceTier,
    bool IsAvailable,
    string DisplayText,
    string FormattedValue,
    double? NumericValue = null,
    double? NormalizedRatio = null,
    bool? IsEnabled = null,
    bool? IsActive = null,
    FieldAlertState AlertState = FieldAlertState.None,
    string? ToggleActionName = null,
    bool InvertToggle = false);
