namespace C5CNet.Core.Actions;

/// <summary>
/// Dynamically discovered game action from <c>ListTriggerableActions</c>.
/// </summary>
public sealed record ActionDescriptor(
    string ActionName,
    string Category,
    bool Holdable);
