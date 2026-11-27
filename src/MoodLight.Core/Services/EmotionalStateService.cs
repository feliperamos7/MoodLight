using MoodLight.Core.Models;

namespace MoodLight.Core.Services;

public sealed class EmotionalStateChangedEventArgs(
    EmotionalState previous,
    EmotionalState current,
    ChangeSource source,
    DateTimeOffset timestampUtc) : EventArgs
{
    public EmotionalState Previous { get; } = previous;
    public EmotionalState Current { get; } = current;
    public ChangeSource Source { get; } = source;
    public DateTimeOffset TimestampUtc { get; } = timestampUtc;
}

/// <summary>
/// Single source of truth for the currently declared emotional state.
/// Not thread-safe by design: every caller (overlay, hotkeys, tray) runs on the UI thread.
/// </summary>
public sealed class EmotionalStateService(TimeProvider timeProvider)
{
    private readonly TimeProvider _timeProvider = timeProvider;

    /// <summary>The app always starts neutral: it never assumes the user is fine.</summary>
    public EmotionalState Current { get; private set; } = EmotionalState.Neutral;

    public event EventHandler<EmotionalStateChangedEventArgs>? StateChanged;

    /// <summary>
    /// Changes the state. Returns <c>false</c> (and raises nothing) when the requested state
    /// is already the current one, so repeated clicks never create duplicate records.
    /// </summary>
    public bool TrySetState(EmotionalState state, ChangeSource source)
    {
        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(nameof(state), state, null);
        }

        if (state == Current)
        {
            return false;
        }

        var previous = Current;
        Current = state;
        StateChanged?.Invoke(this, new EmotionalStateChangedEventArgs(previous, state, source, _timeProvider.GetUtcNow()));
        return true;
    }
}
