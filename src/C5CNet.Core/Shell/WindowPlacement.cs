using C5CNet.Core.Config;

namespace C5CNet.Core.Shell;

/// <summary>
/// Represents an active monitor working area in virtual desktop device pixels.
/// </summary>
public sealed record MonitorWorkArea(
    int X,
    int Y,
    int Width,
    int Height,
    bool IsPrimary = false)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool IsValid => Width > 0 && Height > 0;
}

/// <summary>
/// Pure window placement validator that keeps saved bounds on-screen across active monitors
/// and falls back to the centered primary monitor working area when a monitor is unplugged.
/// </summary>
public static class WindowPlacement
{
    public const int DefaultWidth = 1024;
    public const int DefaultHeight = 680;
    public const int MinWidth = 320;
    public const int MinHeight = 240;

    public static WindowBounds Validate(
        WindowBounds? savedBounds,
        IReadOnlyList<MonitorWorkArea> monitors)
    {
        ArgumentNullException.ThrowIfNull(monitors);

        var validMonitors = monitors.Where(m => m.IsValid).ToArray();
        if (validMonitors.Length == 0)
        {
            return savedBounds is { Width: > 0, Height: > 0 }
                ? savedBounds
                : new WindowBounds(0, 0, DefaultWidth, DefaultHeight);
        }

        var primary = validMonitors.FirstOrDefault(m => m.IsPrimary) ?? validMonitors[0];

        if (savedBounds is not { Width: > 0, Height: > 0 })
        {
            return CenterIn(primary, DefaultWidth, DefaultHeight);
        }

        var targetMonitor = FindBestIntersectingMonitor(savedBounds, validMonitors);
        if (targetMonitor is null)
        {
            return CenterIn(primary, savedBounds.Width, savedBounds.Height);
        }

        return ClampTo(targetMonitor, savedBounds);
    }

    private static MonitorWorkArea? FindBestIntersectingMonitor(
        WindowBounds bounds,
        IReadOnlyList<MonitorWorkArea> monitors)
    {
        MonitorWorkArea? best = null;
        long bestArea = 0;

        foreach (var monitor in monitors)
        {
            var area = IntersectionArea(bounds, monitor);
            if (area > bestArea)
            {
                bestArea = area;
                best = monitor;
            }
        }

        return best;
    }

    private static long IntersectionArea(WindowBounds bounds, MonitorWorkArea monitor)
    {
        var left = Math.Max(bounds.X, monitor.X);
        var top = Math.Max(bounds.Y, monitor.Y);
        var right = Math.Min((long)bounds.X + bounds.Width, monitor.Right);
        var bottom = Math.Min((long)bounds.Y + bounds.Height, monitor.Bottom);

        var width = right - left;
        var height = bottom - top;
        return width > 0 && height > 0 ? width * height : 0;
    }

    private static WindowBounds ClampTo(MonitorWorkArea monitor, WindowBounds bounds)
    {
        var width = Math.Clamp(bounds.Width, Math.Min(MinWidth, monitor.Width), monitor.Width);
        var height = Math.Clamp(bounds.Height, Math.Min(MinHeight, monitor.Height), monitor.Height);
        var x = Math.Clamp(bounds.X, monitor.X, monitor.Right - width);
        var y = Math.Clamp(bounds.Y, monitor.Y, monitor.Bottom - height);

        return new WindowBounds(x, y, width, height);
    }

    private static WindowBounds CenterIn(MonitorWorkArea monitor, int desiredWidth, int desiredHeight)
    {
        var width = Math.Clamp(desiredWidth, Math.Min(MinWidth, monitor.Width), monitor.Width);
        var height = Math.Clamp(desiredHeight, Math.Min(MinHeight, monitor.Height), monitor.Height);
        var x = monitor.X + (monitor.Width - width) / 2;
        var y = monitor.Y + (monitor.Height - height) / 2;

        return new WindowBounds(x, y, width, height);
    }
}
