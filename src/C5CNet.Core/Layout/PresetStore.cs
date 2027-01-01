using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace C5CNet.Core.Layout;

/// <summary>
/// Persists User Preset Memories in <c>presets.json</c> separately from immutable
/// <see cref="SuggestedPresets"/> (<c>ADR-016</c>, <c>CTRL-05</c>).
/// </summary>
public sealed class PresetStore
{
    public const int CurrentSchemaVersion = 1;
    public const int MaxImportBytes = 128 * 1024;
    public const int MaxWidgetsPerPreset = 64;

    private static readonly JsonSerializerOptions StorageJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) }
    };

    private static readonly JsonSerializerOptions StrictImportJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowTrailingCommas = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) }
    };

    private readonly string _filePath;
    private readonly TimeProvider _timeProvider;
    private readonly object _gate = new();

    public PresetStore(string filePath, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public IReadOnlyList<LayoutPreset> LoadUserPresets()
    {
        lock (_gate)
        {
            return LoadUserPresetsLocked();
        }
    }

    public LayoutPreset SaveUserPreset(LayoutPreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);

        var (normalized, error) = ValidateAndNormalizePreset(preset, forceUserPreset: true);
        if (normalized is null)
        {
            throw new ArgumentException(error ?? "Invalid layout preset.", nameof(preset));
        }

        lock (_gate)
        {
            var existing = LoadUserPresetsLocked().ToList();
            var index = existing.FindIndex(p => string.Equals(p.Id, normalized.Id, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                existing[index] = normalized;
            }
            else
            {
                existing.Add(normalized);
            }

            WriteCollectionLocked(existing);
            return normalized;
        }
    }

    public bool DeleteUserPreset(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return false;
        }

        lock (_gate)
        {
            var existing = LoadUserPresetsLocked().ToList();
            var removed = existing.RemoveAll(p => string.Equals(p.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));
            if (removed == 0)
            {
                return false;
            }

            WriteCollectionLocked(existing);
            return true;
        }
    }

    public LayoutPreset? ResetToSuggested(string suggestedId)
    {
        var suggested = SuggestedPresets.GetById(suggestedId);
        if (suggested is null)
        {
            return null;
        }

        lock (_gate)
        {
            var existing = LoadUserPresetsLocked().ToList();
            var removed = existing.RemoveAll(p => string.Equals(p.Id, suggested.Id, StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                WriteCollectionLocked(existing);
            }
        }

        return suggested with
        {
            Widgets = Array.AsReadOnly(suggested.Widgets.ToArray())
        };
    }

    public string? ExportPresetJson(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var trimmedId = id.Trim();
        LayoutPreset? target;
        lock (_gate)
        {
            target = LoadUserPresetsLocked()
                .FirstOrDefault(p => string.Equals(p.Id, trimmedId, StringComparison.OrdinalIgnoreCase));
        }

        target ??= SuggestedPresets.GetById(trimmedId);
        if (target is null)
        {
            return null;
        }

        return JsonSerializer.Serialize(target, StrictImportJsonOptions);
    }

    public PresetImportResult ImportPresetJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new PresetImportResult(false, Error: "Preset JSON payload cannot be empty.");
        }

        if (Encoding.UTF8.GetByteCount(json) > MaxImportBytes)
        {
            return new PresetImportResult(false, Error: $"Preset JSON exceeds {MaxImportBytes / 1024} KB limit.");
        }

        LayoutPreset? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<LayoutPreset>(json, StrictImportJsonOptions);
        }
        catch (JsonException ex)
        {
            return new PresetImportResult(false, Error: $"Malformed or unsupported preset JSON: {ex.Message}");
        }

        if (parsed is null)
        {
            return new PresetImportResult(false, Error: "Preset JSON did not contain a preset object.");
        }

        var (normalized, error) = ValidateAndNormalizePreset(parsed, forceUserPreset: true);
        if (normalized is null)
        {
            return new PresetImportResult(false, Error: error ?? "Invalid preset definition.");
        }

        lock (_gate)
        {
            var existing = LoadUserPresetsLocked().ToList();
            var index = existing.FindIndex(p => string.Equals(p.Id, normalized.Id, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                existing[index] = normalized;
            }
            else
            {
                existing.Add(normalized);
            }

            WriteCollectionLocked(existing);
        }

        return new PresetImportResult(true, Preset: normalized);
    }

    private IReadOnlyList<LayoutPreset> LoadUserPresetsLocked()
    {
        if (!File.Exists(_filePath))
        {
            return Array.Empty<LayoutPreset>();
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var collection = JsonSerializer.Deserialize<UserPresetCollection>(json, StorageJsonOptions);
            if (collection?.Presets is not null)
            {
                var valid = new List<LayoutPreset>();
                foreach (var preset in collection.Presets)
                {
                    var (normalized, _) = ValidateAndNormalizePreset(preset, forceUserPreset: true);
                    if (normalized is not null)
                    {
                        valid.Add(normalized);
                    }
                }

                return Array.AsReadOnly(valid.ToArray());
            }
        }
        catch (JsonException)
        {
            // Handled below by creating a .corrupt backup and returning empty defaults.
        }

        BackupCorruptFileLocked();
        return Array.Empty<LayoutPreset>();
    }

    private void WriteCollectionLocked(IReadOnlyList<LayoutPreset> presets)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var collection = new UserPresetCollection(CurrentSchemaVersion, presets);
        var tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            var json = JsonSerializer.Serialize(collection, StorageJsonOptions);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
            throw;
        }
    }

    private void BackupCorruptFileLocked()
    {
        var stamp = _timeProvider.GetUtcNow().ToString("yyyyMMddHHmmss");
        var backupPath = $"{_filePath}.{stamp}.corrupt";
        File.Copy(_filePath, backupPath, overwrite: true);
    }

    private static (LayoutPreset? Preset, string? Error) ValidateAndNormalizePreset(
        LayoutPreset preset,
        bool forceUserPreset)
    {
        if (string.IsNullOrWhiteSpace(preset.Id) || preset.Id.Trim().Length > 64)
        {
            return (null, "Preset id must be 1..64 non-whitespace characters.");
        }

        if (string.IsNullOrWhiteSpace(preset.Name) || preset.Name.Trim().Length > 80)
        {
            return (null, "Preset name must be 1..80 non-whitespace characters.");
        }

        if (string.IsNullOrWhiteSpace(preset.RoleKey) || preset.RoleKey.Trim().Length > 64)
        {
            return (null, "Preset roleKey must be 1..64 non-whitespace characters.");
        }

        if (string.IsNullOrWhiteSpace(preset.Tab) || preset.Tab.Trim().Length > 32)
        {
            return (null, "Preset tab must be 1..32 non-whitespace characters.");
        }

        if (preset.Widgets is null || preset.Widgets.Count == 0 || preset.Widgets.Count > MaxWidgetsPerPreset)
        {
            return (null, $"Preset must contain 1..{MaxWidgetsPerPreset} widgets.");
        }

        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalizedWidgets = new List<LayoutWidgetPlacement>(preset.Widgets.Count);

        foreach (var widget in preset.Widgets)
        {
            if (widget is null || string.IsNullOrWhiteSpace(widget.WidgetId) || widget.WidgetId.Trim().Length > 64)
            {
                return (null, "Widget id must be 1..64 non-whitespace characters.");
            }

            if (!Enum.IsDefined(typeof(WidgetSize), widget.Size))
            {
                return (null, $"Invalid widget size '{widget.Size}'. Allowed sizes are S, M, L.");
            }

            if (widget.Order < 0)
            {
                return (null, "Widget order must be >= 0.");
            }

            var trimmedWidgetId = widget.WidgetId.Trim();
            if (!seenIds.Add(trimmedWidgetId))
            {
                return (null, $"Duplicate widget id '{trimmedWidgetId}' in preset.");
            }

            normalizedWidgets.Add(new LayoutWidgetPlacement(
                trimmedWidgetId,
                widget.Visible,
                widget.Size,
                widget.Order));
        }

        normalizedWidgets.Sort((a, b) => a.Order.CompareTo(b.Order));

        var normalized = new LayoutPreset(
            Id: preset.Id.Trim(),
            Name: preset.Name.Trim(),
            RoleKey: preset.RoleKey.Trim(),
            Tab: preset.Tab.Trim(),
            Widgets: Array.AsReadOnly(normalizedWidgets.ToArray()),
            IsSuggested: !forceUserPreset && preset.IsSuggested,
            SourceSuggestedId: string.IsNullOrWhiteSpace(preset.SourceSuggestedId)
                ? null
                : preset.SourceSuggestedId.Trim());

        return (normalized, null);
    }
}
