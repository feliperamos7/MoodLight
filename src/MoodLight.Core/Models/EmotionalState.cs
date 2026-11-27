namespace MoodLight.Core.Models;

/// <summary>
/// Emotional state declared by the user. Values are persisted, so never renumber them.
/// </summary>
public enum EmotionalState
{
    Neutral = 0,
    Green = 1,
    Yellow = 2,
    Red = 3,
}

/// <summary>
/// Where a state change came from.
/// </summary>
public enum ChangeSource
{
    Overlay = 0,
    Hotkey = 1,
    Tray = 2,

    /// <summary>Automatic reset to neutral (app start, resume, new day...).</summary>
    System = 3,
}
