using System.Text.Json;

namespace C5CNet.Core.Config;

/// <summary>
/// Loads and atomically persists <see cref="AppSettings"/> as local JSON.
/// Corrupt files are backed up with a <c>.corrupt</c> timestamp without deleting the original.
/// </summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _filePath;
    private readonly TimeProvider _timeProvider;

    public SettingsStore(string filePath, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public AppSettings Load()
    {
        if (!File.Exists(_filePath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (settings is not null)
            {
                return settings;
            }
        }
        catch (JsonException)
        {
            // Handled below by backing up the corrupt file and returning defaults.
        }

        BackupCorruptFile();
        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            var json = JsonSerializer.Serialize(settings, JsonOptions);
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

    private void BackupCorruptFile()
    {
        var stamp = _timeProvider.GetUtcNow().ToString("yyyyMMddHHmmss");
        var backupPath = $"{_filePath}.{stamp}.corrupt";
        File.Copy(_filePath, backupPath, overwrite: true);
    }
}
