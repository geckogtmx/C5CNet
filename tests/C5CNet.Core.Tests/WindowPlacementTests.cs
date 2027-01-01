using C5CNet.Core.Config;
using C5CNet.Core.Shell;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class WindowPlacementTests
{
    [Fact]
    public void ApplyNoActivate_SetsBitPreservesOthers()
    {
        const int existingStyle = 0x00040000 | 0x00000008; // WS_EX_APPWINDOW | WS_EX_TOPMOST

        var updated = WindowStyles.ApplyNoActivate(existingStyle);

        Assert.Equal(0x08000000, WindowStyles.WS_EX_NOACTIVATE);
        Assert.Equal(0x0021, WindowStyles.WM_MOUSEACTIVATE);
        Assert.Equal(3, WindowStyles.MA_NOACTIVATE);
        Assert.NotEqual(0, updated & WindowStyles.WS_EX_NOACTIVATE);
        Assert.Equal(existingStyle, updated & ~WindowStyles.WS_EX_NOACTIVATE);
    }

    [Fact]
    public void Validate_KeepsValidMonitor2Bounds()
    {
        var monitors = new[]
        {
            new MonitorWorkArea(0, 0, 1920, 1040, IsPrimary: true),
            new MonitorWorkArea(1920, 0, 1920, 1040, IsPrimary: false)
        };
        var saved = new WindowBounds(2100, 120, 900, 620);

        var result = WindowPlacement.Validate(saved, monitors);

        Assert.Equal(saved, result);
    }

    [Fact]
    public void Validate_ClampsPartiallyOffscreenMonitor2Bounds()
    {
        var monitors = new[]
        {
            new MonitorWorkArea(0, 0, 1920, 1040, IsPrimary: true),
            new MonitorWorkArea(1920, 0, 1920, 1040, IsPrimary: false)
        };
        var saved = new WindowBounds(3500, 800, 900, 600);

        var result = WindowPlacement.Validate(saved, monitors);

        Assert.Equal(new WindowBounds(2940, 440, 900, 600), result);
    }

    [Fact]
    public void Validate_FallsBackToPrimaryWhenMonitorUnplugged()
    {
        var monitors = new[]
        {
            new MonitorWorkArea(0, 0, 1920, 1040, IsPrimary: true)
        };
        var savedOnUnpluggedMonitor2 = new WindowBounds(2100, 120, 900, 600);

        var result = WindowPlacement.Validate(savedOnUnpluggedMonitor2, monitors);

        Assert.Equal(new WindowBounds(510, 220, 900, 600), result);
    }

    [Fact]
    public void Validate_NullOrInvalidSavedBounds_CentersDefaultOnPrimary()
    {
        var monitors = new[]
        {
            new MonitorWorkArea(0, 0, 1920, 1040, IsPrimary: true)
        };

        var fromNull = WindowPlacement.Validate(null, monitors);
        var fromInvalid = WindowPlacement.Validate(new WindowBounds(100, 100, 0, -5), monitors);

        var expected = new WindowBounds(
            (1920 - WindowPlacement.DefaultWidth) / 2,
            (1040 - WindowPlacement.DefaultHeight) / 2,
            WindowPlacement.DefaultWidth,
            WindowPlacement.DefaultHeight);

        Assert.Equal(expected, fromNull);
        Assert.Equal(expected, fromInvalid);
    }
}
