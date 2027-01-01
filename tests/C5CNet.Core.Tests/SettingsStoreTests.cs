using C5CNet.Core.Config;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _settingsPath;

    public SettingsStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"c5cnet-settings-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _settingsPath = Path.Combine(_tempDir, "settings.json");
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaults()
    {
        var store = new SettingsStore(_settingsPath);

        var settings = store.Load();

        Assert.Equal(AppSettings.DefaultHost, settings.Host);
        Assert.Equal(AppSettings.DefaultPort, settings.Port);
        Assert.Equal(AppSettings.DefaultLanPort, settings.LanPort);
        Assert.False(settings.LanEnabled);
        Assert.Null(settings.WindowBounds);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllProperties()
    {
        var store = new SettingsStore(_settingsPath);
        var expected = new AppSettings
        {
            Host = "127.0.0.1",
            Port = 2942,
            LanPort = 9090,
            LanEnabled = true,
            WindowBounds = new WindowBounds(1920, 40, 1280, 720)
        };

        store.Save(expected);
        var actual = store.Load();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Load_WhenJsonCorrupt_CreatesCorruptBackupWithoutDeletingOriginalAndReturnsDefaults()
    {
        const string corruptContent = "{ invalid json !!!";
        File.WriteAllText(_settingsPath, corruptContent);
        var fixedTime = new FixedTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 30, 45, TimeSpan.Zero));
        var store = new SettingsStore(_settingsPath, fixedTime);

        var loaded = store.Load();

        Assert.Equal(AppSettings.DefaultHost, loaded.Host);
        Assert.Equal(AppSettings.DefaultPort, loaded.Port);
        Assert.True(File.Exists(_settingsPath));
        Assert.Equal(corruptContent, File.ReadAllText(_settingsPath));

        var expectedBackup = $"{_settingsPath}.20270101123045.corrupt";
        Assert.True(File.Exists(expectedBackup));
        Assert.Equal(corruptContent, File.ReadAllText(expectedBackup));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
