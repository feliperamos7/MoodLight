using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace MoodLight.Core.Settings;

/// <summary>Modifier flags. Values match the Win32 RegisterHotKey MOD_* constants.</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Windows = 0x0008,
}

/// <summary>Actions that can be bound to a global hotkey.</summary>
public enum HotkeyAction
{
    SetGreen,
    SetYellow,
    SetRed,
    SetNeutral,
    ToggleOverlay,
    TogglePositionLock,
    ToggleClickThrough,
}

/// <summary>
/// A key combination such as "Ctrl+Alt+Shift+1". Stored in settings as text so the JSON stays readable.
/// The key is kept as a Win32 virtual-key code.
/// </summary>
public sealed record HotkeyGesture(HotkeyModifiers Modifiers, int VirtualKey)
{
    private static readonly Dictionary<string, int> NamedKeys = BuildNamedKeys();
    private static readonly Dictionary<int, string> KeyNames = NamedKeys
        .GroupBy(kv => kv.Value)
        .ToDictionary(g => g.Key, g => g.First().Key);

    /// <summary>
    /// A global hotkey needs at least one of Ctrl/Alt/Win, otherwise it would
    /// swallow normal typing (e.g. Shift+A) in every application.
    /// </summary>
    public bool IsValid =>
        VirtualKey is > 0 and <= 0xFE
        && (Modifiers & (HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Windows)) != 0;

    public override string ToString()
    {
        var sb = new StringBuilder();
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) sb.Append("Ctrl+");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) sb.Append("Alt+");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) sb.Append("Shift+");
        if (Modifiers.HasFlag(HotkeyModifiers.Windows)) sb.Append("Win+");
        sb.Append(KeyToString(VirtualKey));
        return sb.ToString();
    }

    public static string KeyToString(int virtualKey) =>
        KeyNames.TryGetValue(virtualKey, out var name) ? name : $"0x{virtualKey:X2}";

    public static bool TryParse(string? text, [NotNullWhen(true)] out HotkeyGesture? gesture)
    {
        gesture = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            return false;
        }

        var modifiers = HotkeyModifiers.None;
        for (var i = 0; i < parts.Length - 1; i++)
        {
            var mod = parts[i].ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => HotkeyModifiers.Control,
                "ALT" => HotkeyModifiers.Alt,
                "SHIFT" => HotkeyModifiers.Shift,
                "WIN" or "WINDOWS" => HotkeyModifiers.Windows,
                _ => HotkeyModifiers.None,
            };
            if (mod == HotkeyModifiers.None || modifiers.HasFlag(mod))
            {
                return false;
            }
            modifiers |= mod;
        }

        if (!NamedKeys.TryGetValue(parts[^1].ToUpperInvariant(), out var vk))
        {
            return false;
        }

        var candidate = new HotkeyGesture(modifiers, vk);
        if (!candidate.IsValid)
        {
            return false;
        }

        gesture = candidate;
        return true;
    }

    public static HotkeyGesture Parse(string text) =>
        TryParse(text, out var g) ? g : throw new FormatException($"Atalho invÃ¡lido: '{text}'.");

    private static Dictionary<string, int> BuildNamedKeys()
    {
        var keys = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var c = 'A'; c <= 'Z'; c++) keys[c.ToString()] = c;
        for (var d = 0; d <= 9; d++) keys[d.ToString()] = 0x30 + d;
        for (var f = 1; f <= 24; f++) keys[$"F{f}"] = 0x6F + f;
        for (var n = 0; n <= 9; n++) keys[$"Num{n}"] = 0x60 + n;
        keys["Space"] = 0x20;
        keys["PageUp"] = 0x21;
        keys["PageDown"] = 0x22;
        keys["End"] = 0x23;
        keys["Home"] = 0x24;
        keys["Left"] = 0x25;
        keys["Up"] = 0x26;
        keys["Right"] = 0x27;
        keys["Down"] = 0x28;
        keys["Insert"] = 0x2D;
        keys["Delete"] = 0x2E;
        keys["Pause"] = 0x13;
        return keys;
    }
}
