namespace C5CNet.Core.Shell;

/// <summary>
/// Pure Win32 style constants and bitmask helpers for zero-focus desktop windows (<c>ADR-003</c>).
/// </summary>
public static class WindowStyles
{
    public const int WS_EX_NOACTIVATE = 0x08000000;
    public const int WM_MOUSEACTIVATE = 0x0021;
    public const int MA_NOACTIVATE = 3;

    public static int ApplyNoActivate(int exStyle) => exStyle | WS_EX_NOACTIVATE;
}
