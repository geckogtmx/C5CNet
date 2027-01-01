using C5CNet.Core.Layout;
using C5CNet.Core.Telemetry;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class PresetStoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _presetsPath;

    public PresetStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"c5cnet-presets-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _presetsPath = Path.Combine(_tempDir, "presets.json");
    }

    [Fact]
    public void AllEightSuggestedPresets_PresentAndImmutable()
    {
        var all = SuggestedPresets.All;
        Assert.Equal(8, all.Count);

        var expectedNames = new[]
        {
            RoleModeDetector.OnFoot,
            RoleModeDetector.FlightPilot,
            RoleModeDetector.CombatSecurityEscort,
            RoleModeDetector.TurretCrew,
            RoleModeDetector.Mining,
            RoleModeDetector.Salvage,
            RoleModeDetector.Hauling,
            "Minimal"
        };

        foreach (var name in expectedNames)
        {
            Assert.Contains(all, p => p.Name == name && p.IsSuggested && p.Widgets.Count > 0);
        }

        Assert.NotNull(SuggestedPresets.GetForRole(RoleModeDetector.TurretCrew));
        Assert.NotNull(SuggestedPresets.GetById(SuggestedPresets.MinimalId));

        // Top-level list and per-preset widget collections reject runtime mutation.
        var topList = Assert.IsAssignableFrom<IList<LayoutPreset>>(all);
        Assert.True(topList.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => topList.Add(all[0]));

        var widgetList = Assert.IsAssignableFrom<IList<LayoutWidgetPlacement>>(all[0].Widgets);
        Assert.True(widgetList.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => widgetList.Add(all[0].Widgets[0]));
    }

    [Fact]
    public void SaveAndLoad_RoundTripsWithAtomicBackupOnCorrupt()
    {
        var fixedTime = new FixedTimeProvider(new DateTimeOffset(2027, 1, 1, 14, 15, 30, TimeSpan.Zero));
        var store = new PresetStore(_presetsPath, fixedTime);

        Assert.Empty(store.LoadUserPresets());

        var custom = new LayoutPreset(
            Id: "user-slot-1",
            Name: "My Bounty Layout",
            RoleKey: RoleModeDetector.CombatSecurityEscort,
            Tab: "systems",
            Widgets:
            [
                new("systems-countermeasures", true, WidgetSize.L, 2),
                new("systems-shields-arcs", true, WidgetSize.M, 0),
                new("systems-doors-locks", false, WidgetSize.S, 1)
            ],
            IsSuggested: true, // Store forces user presets to IsSuggested = false.
            SourceSuggestedId: SuggestedPresets.CombatSecurityEscortId);

        var saved = store.SaveUserPreset(custom);
        Assert.False(saved.IsSuggested);
        Assert.Equal("systems-shields-arcs", saved.Widgets[0].WidgetId);
        Assert.Equal("systems-doors-locks", saved.Widgets[1].WidgetId);
        Assert.Equal("systems-countermeasures", saved.Widgets[2].WidgetId);

        var loaded = store.LoadUserPresets();
        var item = Assert.Single(loaded);
        Assert.Equal(saved.Id, item.Id);
        Assert.Equal(saved.Name, item.Name);
        Assert.Equal(saved.Widgets, item.Widgets);

        Assert.True(store.DeleteUserPreset("user-slot-1"));
        Assert.False(store.DeleteUserPreset("user-slot-1"));
        Assert.Empty(store.LoadUserPresets());

        // Corrupt presets.json creates .corrupt backup without deleting original.
        const string corruptJson = "{ broken preset file";
        File.WriteAllText(_presetsPath, corruptJson);

        var recovered = store.LoadUserPresets();
        Assert.Empty(recovered);
        Assert.True(File.Exists(_presetsPath));
        Assert.Equal(corruptJson, File.ReadAllText(_presetsPath));
        Assert.True(File.Exists($"{_presetsPath}.20270101141530.corrupt"));
    }

    [Fact]
    public void ResetToSuggested_RestoresFactoryDefaults()
    {
        var store = new PresetStore(_presetsPath);
        var original = SuggestedPresets.GetById(SuggestedPresets.FlightPilotId)!;

        // Save a user override using the same ID.
        var modified = original with
        {
            Name = "Edited Flight",
            Widgets = [new("flight-attitude-bar", false, WidgetSize.S, 0)]
        };
        store.SaveUserPreset(modified);
        Assert.Single(store.LoadUserPresets());

        var restored = store.ResetToSuggested(SuggestedPresets.FlightPilotId);
        Assert.NotNull(restored);
        Assert.True(restored!.IsSuggested);
        Assert.Equal(original.Name, restored.Name);
        Assert.Equal(original.Widgets, restored.Widgets);
        Assert.Empty(store.LoadUserPresets());

        // Factory collection remains untouched.
        Assert.Equal(original.Widgets, SuggestedPresets.GetById(SuggestedPresets.FlightPilotId)!.Widgets);
        Assert.Null(store.ResetToSuggested("does-not-exist"));
    }

    [Fact]
    public void ExportAndImport_RoundTripsValidPreset()
    {
        var store = new PresetStore(_presetsPath);

        var exported = store.ExportPresetJson(SuggestedPresets.MiningId);
        Assert.False(string.IsNullOrWhiteSpace(exported));
        Assert.Null(store.ExportPresetJson("nonexistent-preset"));

        var imported = store.ImportPresetJson(exported!);
        Assert.True(imported.Succeeded);
        Assert.NotNull(imported.Preset);
        Assert.False(imported.Preset!.IsSuggested);
        Assert.Single(store.LoadUserPresets());
    }

    [Fact]
    public void ImportJson_RejectsOversizedOrMalformedPayload()
    {
        var store = new PresetStore(_presetsPath);

        // > 128 KB payload rejected.
        var oversized = new string('{', PresetStore.MaxImportBytes + 64);
        var oversizedResult = store.ImportPresetJson(oversized);
        Assert.False(oversizedResult.Succeeded);
        Assert.Contains("128 KB", oversizedResult.Error, StringComparison.OrdinalIgnoreCase);

        // Invalid widget size string ("XL") rejected.
        const string invalidSizeJson = """
            {
              "id": "bad-size",
              "name": "Bad Size",
              "roleKey": "Flight / Pilot",
              "tab": "flight",
              "widgets": [
                { "widgetId": "flight-attitude-bar", "visible": true, "size": "XL", "order": 0 }
              ]
            }
            """;
        Assert.False(store.ImportPresetJson(invalidSizeJson).Succeeded);

        // Numeric widget size (99) rejected.
        const string numericSizeJson = """
            {
              "id": "bad-size-num",
              "name": "Bad Size Num",
              "roleKey": "Flight / Pilot",
              "tab": "flight",
              "widgets": [
                { "widgetId": "flight-attitude-bar", "visible": true, "size": 99, "order": 0 }
              ]
            }
            """;
        Assert.False(store.ImportPresetJson(numericSizeJson).Succeeded);

        // Empty ID rejected.
        const string emptyIdJson = """
            {
              "id": "   ",
              "name": "Empty ID",
              "roleKey": "Flight / Pilot",
              "tab": "flight",
              "widgets": [
                { "widgetId": "flight-attitude-bar", "visible": true, "size": "M", "order": 0 }
              ]
            }
            """;
        Assert.False(store.ImportPresetJson(emptyIdJson).Succeeded);

        // Unknown top-level structure rejected.
        const string unknownFieldJson = """
            {
              "id": "unknown-prop",
              "name": "Unknown Prop",
              "roleKey": "Flight / Pilot",
              "tab": "flight",
              "unexpectedProperty": true,
              "widgets": [
                { "widgetId": "flight-attitude-bar", "visible": true, "size": "M", "order": 0 }
              ]
            }
            """;
        Assert.False(store.ImportPresetJson(unknownFieldJson).Succeeded);

        // Empty payload & malformed JSON rejected.
        Assert.False(store.ImportPresetJson("").Succeeded);
        Assert.False(store.ImportPresetJson("{not-json").Succeeded);

        Assert.Empty(store.LoadUserPresets());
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
