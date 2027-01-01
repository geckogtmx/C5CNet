namespace C5CNet.Core.Actions;

/// <summary>
/// Identifies the input source for an action trigger request (§4 compliance guard).
/// Only direct, single human inputs (<see cref="DirectUserClick"/>,
/// <see cref="StreamDeckPress"/>, and <see cref="PairedLanTap"/>) are permitted
/// to invoke <c>TriggerGameAction</c>.
/// </summary>
public enum ActionOrigin
{
    Unknown = 0,
    DirectUserClick = 1,
    AutomatedLoop = 2,
    BackgroundTimer = 3,
    StreamDeckPress = 4,
    PairedLanTap = 5
}

/// <summary>
/// Maps all 7 <c>TriggerGameActionStatus</c> game statuses plus client-side guard outcomes.
/// </summary>
public enum ActionStatus
{
    Unspecified = 0,
    Ok = 1,
    UnknownAction = 2,
    MapInactive = 3,
    RateLimited = 4,
    Failed = 5,
    HoldNotAllowed = 6,
    Filtered = 7,
    AuthFailed = 8,
    Disconnected = 9,
    RejectedOrigin = 10
}

/// <summary>
/// Outcome of an explicit player action trigger attempt.
/// </summary>
public sealed record ActionResult(
    ActionStatus Status,
    string ActionName,
    string? Message = null)
{
    public bool Succeeded => Status == ActionStatus.Ok;
}

/// <summary>
/// A discovered action paired with any matching <c>SdkFieldCatalog</c> toggle field IDs.
/// </summary>
public sealed record GroupedActionItem(
    string ActionName,
    string Category,
    bool Holdable,
    IReadOnlyList<string> ToggleFieldIds);

/// <summary>
/// Discovered actions grouped by their Star Citizen category.
/// </summary>
public sealed record ActionCategoryGroup(
    string Category,
    IReadOnlyList<GroupedActionItem> Actions);
