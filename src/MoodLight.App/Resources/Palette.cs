using System.Windows.Media;
using MoodLight.Core.Models;

namespace MoodLight.App.Resources;

/// <summary>Overlay color palette.</summary>
internal static class Palette
{
    public static readonly Color Green = Color.FromRgb(0x22, 0xC5, 0x5E);
    public static readonly Color Yellow = Color.FromRgb(0xEA, 0xB3, 0x08);
    public static readonly Color Red = Color.FromRgb(0xEF, 0x44, 0x44);
    public static readonly Color Body = Color.FromRgb(0x18, 0x18, 0x1B);
    public static readonly Color InactiveLight = Color.FromRgb(0x27, 0x27, 0x2A);
    public static readonly Color Border = Color.FromRgb(0x3F, 0x3F, 0x46);

    public static Color ColorFor(EmotionalState state) => state switch
    {
        EmotionalState.Green => Green,
        EmotionalState.Yellow => Yellow,
        EmotionalState.Red => Red,
        _ => InactiveLight,
    };
}
