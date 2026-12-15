using System;
using System.Windows.Media;
using Microsoft.Win32;

namespace DeskFold.UI;

internal static class Theme
{
    private static readonly bool DarkMode = ReadDarkMode();

    public static bool IsDark => DarkMode;

    public static Brush TileBackground { get; } = Freeze(DarkMode
        ? Color.FromArgb(0xE6, 0x1E, 0x1E, 0x20)
        : Color.FromArgb(0xF2, 0xFF, 0xFF, 0xFF));

    public static Brush TileBorder { get; } = Freeze(DarkMode
        ? Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF)
        : Color.FromArgb(0x1F, 0x00, 0x00, 0x00));

    public static Brush TileBorderHover { get; } = Freeze(DarkMode
        ? Color.FromArgb(0x9E, 0xFF, 0xFF, 0xFF)
        : Color.FromArgb(0x66, 0x00, 0x00, 0x00));

    public static Brush Text { get; } = Freeze(DarkMode
        ? Color.FromRgb(0xF3, 0xF3, 0xF3)
        : Color.FromRgb(0x1B, 0x1B, 0x1B));

    public static Brush TextMuted { get; } = Freeze(DarkMode
        ? Color.FromRgb(0xA0, 0xA0, 0xA0)
        : Color.FromRgb(0x60, 0x60, 0x60));

    public static Brush PanelBackground { get; } = Freeze(DarkMode
        ? Color.FromArgb(0xF7, 0x20, 0x20, 0x22)
        : Color.FromArgb(0xF7, 0xFA, 0xFA, 0xFA));

    public static Brush PanelBorder { get; } = Freeze(DarkMode
        ? Color.FromArgb(0x3D, 0xFF, 0xFF, 0xFF)
        : Color.FromArgb(0x24, 0x00, 0x00, 0x00));

    public static Brush ItemHover { get; } = Freeze(DarkMode
        ? Color.FromArgb(0x2A, 0xFF, 0xFF, 0xFF)
        : Color.FromArgb(0x14, 0x00, 0x00, 0x00));

    public static Brush ItemReorderTarget { get; } = Freeze(DarkMode
        ? Color.FromArgb(0x44, 0x60, 0xA5, 0xFA)
        : Color.FromArgb(0x33, 0x00, 0x78, 0xD4));

    public static Brush Accent { get; } = Freeze(Color.FromRgb(0x00, 0x78, 0xD4));

    public static Brush Danger { get; } = Freeze(DarkMode
        ? Color.FromRgb(0xFF, 0x8A, 0x80)
        : Color.FromRgb(0xB3, 0x26, 0x1A));

    private static Brush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static bool ReadDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
