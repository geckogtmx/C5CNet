using System.Text.Json;
using C5CNet.Core.Telemetry;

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
                return Sanitize(settings);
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

    private static AppSettings Sanitize(AppSettings settings)
    {
        var host = LoopbackGuard.IsLoopbackHost(settings.Host)
            ? settings.Host.Trim()
            : AppSettings.DefaultHost;
        var port = settings.Port is >= 1 and <= 65535
            ? settings.Port
            : AppSettings.DefaultPort;
        var lanPort = settings.LanPort is >= 0 and <= 65535
            ? settings.LanPort
            : AppSettings.DefaultLanPort;
        var activePresetId = string.IsNullOrWhiteSpace(settings.ActivePresetId)
            ? null
            : settings.ActivePresetId.Trim();

        return settings with
        {
            Host = host,
            Port = port,
            LanPort = lanPort,
            ActivePresetId = activePresetId
        };
    }

    private void BackupCorruptFile()
    {
        var stamp = _timeProvider.GetUtcNow().ToString("yyyyMMddHHmmss");
        var backupPath = $"{_filePath}.{stamp}.corrupt";
        File.Copy(_filePath, backupPath, overwrite: true);
    }
}
