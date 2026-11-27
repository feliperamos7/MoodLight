namespace MoodLight.Core.Settings;

public enum OverlayOrientation
{
    Vertical,
    Horizontal,
}

/// <summary>Top-left corner of the overlay in physical screen pixels (DPI independent across monitors).</summary>
public sealed record ScreenPosition(int X, int Y);

public sealed class OverlaySettings
{
    public const double MinScale = 0.6;
    public const double MaxScale = 2.5;
    public const double MinOpacity = 0.3;
    public const double MaxOpacity = 1.0;

    public double Scale { get; set; } = 1.0;
    public double Opacity { get; set; } = 1.0;
    public OverlayOrientation Orientation { get; set; } = OverlayOrientation.Vertical;
    public bool AnimationsEnabled { get; set; } = true;
    public bool GlowEnabled { get; set; } = true;
    public bool StartVisible { get; set; } = true;
    public bool AlwaysOnTop { get; set; } = true;
    public bool IsPositionLocked { get; set; }
    public bool IsClickThrough { get; set; }

    /// <summary>Null means "use the default corner of the primary monitor".</summary>
    public ScreenPosition? Position { get; set; }

    internal void Normalize()
    {
        Scale = double.IsFinite(Scale) ? Math.Clamp(Scale, MinScale, MaxScale) : 1.0;
        Opacity = double.IsFinite(Opacity) ? Math.Clamp(Opacity, MinOpacity, MaxOpacity) : 1.0;
        if (!Enum.IsDefined(Orientation)) Orientation = OverlayOrientation.Vertical;
    }
}

public sealed class AppSettings
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public OverlaySettings Overlay { get; set; } = new();

    /// <summary>
    /// Gesture text per action ("Ctrl+Alt+Shift+1"). A null/empty value disables that hotkey.
    /// </summary>
    public Dictionary<HotkeyAction, string?> Hotkeys { get; set; } = DefaultHotkeys();

    public static Dictionary<HotkeyAction, string?> DefaultHotkeys() => new()
    {
        [HotkeyAction.SetGreen] = "Ctrl+Alt+Shift+1",
        [HotkeyAction.SetYellow] = "Ctrl+Alt+Shift+2",
        [HotkeyAction.SetRed] = "Ctrl+Alt+Shift+3",
        [HotkeyAction.SetNeutral] = "Ctrl+Alt+Shift+4",
        [HotkeyAction.ToggleOverlay] = "Ctrl+Alt+Shift+H",
        [HotkeyAction.TogglePositionLock] = "Ctrl+Alt+Shift+L",
        [HotkeyAction.ToggleClickThrough] = "Ctrl+Alt+Shift+T",
    };

    /// <summary>Repairs values that may come from a hand-edited or older settings file.</summary>
    public void Normalize()
    {
        Overlay ??= new OverlaySettings();
        Overlay.Normalize();
        Hotkeys ??= DefaultHotkeys();

        // New actions added in later versions get their default binding.
        foreach (var (action, gesture) in DefaultHotkeys())
        {
            Hotkeys.TryAdd(action, gesture);
        }

        foreach (var key in Hotkeys.Keys.Where(k => !Enum.IsDefined(k)).ToList())
        {
            Hotkeys.Remove(key);
        }

        Version = CurrentVersion;
    }
}
