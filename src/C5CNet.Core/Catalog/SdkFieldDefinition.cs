using System.Text.Json.Serialization;

namespace C5CNet.Core.Catalog;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SdkFieldKind
{
    Scalar,
    Ratio01,
    Gauge,
    Enum,
    Bool,
    Count
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CadenceTier
{
    Fast20Hz,
    Slow4Hz
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FieldAlertState
{
    None,
    Nominal,
    Caution,
    Warning,
    Danger,
    Critical,
    Off
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SummarizeRule
{
    None,
    ThousandK,
    Duration,
    Distance
}

public sealed record ThresholdBand(
    double? Warning = null,
    double? Danger = null,
    double? Critical = null);

/// <summary>
/// Canonical field definition grounded in pinned <c>third_party/starcitizen-sdk/fields.toml</c>.
/// </summary>
public sealed record SdkFieldDefinition(
    string Id,
    string Label,
    string LongLabel,
    SdkFieldKind Kind,
    CadenceTier CadenceTier,
    string? Unit = null,
    int Precision = 0,
    double? TransformMultiplier = null,
    double? Deadband = null,
    double? HighMagnitudeSentinel = null,
    string? ZeroSentinel = null,
    SummarizeRule Summarize = SummarizeRule.None,
    double? SummarizeThreshold = null,
    ThresholdBand? LowThresholds = null,
    ThresholdBand? HighThresholds = null,
    string? BoolOnWord = null,
    string? BoolOffWord = null,
    IReadOnlyList<string>? Levels = null,
    string? ToggleActionName = null,
    bool InvertToggle = false,
    string? CycleForwardAction = null,
    string? CycleBackAction = null);
