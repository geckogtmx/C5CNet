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
            WindowBounds = new WindowBounds(1920, 40, 1280, 720),
            AutoRoleSwitchEnabled = false,
            ActivePresetId = "custom-slot-1"
        };

        store.Save(expected);
        var actual = store.Load();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void LegacyV01Settings_DeserializesWithAutoRoleDefaultTrue()
    {
        const string legacyJson = """
            {
              "host": "127.0.0.1",
              "port": 2942,
              "lanPort": 8081,
              "lanEnabled": true,
              "windowBounds": {
                "x": 100,
                "y": 50,
                "width": 1200,
                "height": 800
              }
            }
            """;
        File.WriteAllText(_settingsPath, legacyJson);
        var store = new SettingsStore(_settingsPath);

        var settings = store.Load();

        Assert.Equal("127.0.0.1", settings.Host);
        Assert.Equal(2942, settings.Port);
        Assert.Equal(8081, settings.LanPort);
        Assert.True(settings.LanEnabled);
        Assert.Equal(new WindowBounds(100, 50, 1200, 800), settings.WindowBounds);
        Assert.True(settings.AutoRoleSwitchEnabled);
        Assert.Null(settings.ActivePresetId);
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

    [Fact]
    public void Load_ClampsOutOfRangePortsAndNonLoopbackHostToSafeDefaults()
    {
        const string unsafeJson = """
            {
              "host": "192.168.1.99",
              "port": -5,
              "lanPort": 99999,
              "lanEnabled": true,
              "activePresetId": "   "
            }
            """;
        File.WriteAllText(_settingsPath, unsafeJson);
        var store = new SettingsStore(_settingsPath);

        var loaded = store.Load();

        Assert.Equal(AppSettings.DefaultHost, loaded.Host);
        Assert.Equal(AppSettings.DefaultPort, loaded.Port);
        Assert.Equal(AppSettings.DefaultLanPort, loaded.LanPort);
        Assert.True(loaded.LanEnabled);
        Assert.Null(loaded.ActivePresetId);
    }

    [Fact]
    public void DpapiPassphraseStore_Load_QuarantinesCorruptCiphertextWithoutThrowing()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var dpapiPath = Path.Combine(_tempDir, "passphrase.dpapi");
        var corruptBytes = new byte[] { 0xDE, 0xAD, 0xBE, 0xEF, 0x01, 0x02 };
        File.WriteAllBytes(dpapiPath, corruptBytes);

        var fixedTime = new FixedTimeProvider(new DateTimeOffset(2027, 1, 1, 15, 0, 0, TimeSpan.Zero));
        var store = new DpapiPassphraseStore(dpapiPath, fixedTime);
        Assert.True(store.HasPassphrase);

        var loaded = store.Load();

        Assert.Null(loaded);
        Assert.False(store.HasPassphrase);
        Assert.True(File.Exists($"{dpapiPath}.20270101150000.corrupt"));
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
