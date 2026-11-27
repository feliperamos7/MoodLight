using MoodLight.Core.Models;
using MoodLight.Core.Services;

namespace MoodLight.Tests;

public class EmotionalStateServiceTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Starts_in_neutral_state()
    {
        var service = new EmotionalStateService(new ManualTimeProvider(Start));
        Assert.Equal(EmotionalState.Neutral, service.Current);
    }

    [Fact]
    public void Changing_state_raises_event_with_previous_state_source_and_utc_timestamp()
    {
        var clock = new ManualTimeProvider(Start);
        var service = new EmotionalStateService(clock);
        var events = new List<EmotionalStateChangedEventArgs>();
        service.StateChanged += (_, e) => events.Add(e);

        Assert.True(service.TrySetState(EmotionalState.Green, ChangeSource.Overlay));
        clock.Advance(TimeSpan.FromMinutes(30));
        Assert.True(service.TrySetState(EmotionalState.Red, ChangeSource.Hotkey));

        Assert.Equal(EmotionalState.Red, service.Current);
        Assert.Collection(events,
            e =>
            {
                Assert.Equal(EmotionalState.Neutral, e.Previous);
                Assert.Equal(EmotionalState.Green, e.Current);
                Assert.Equal(ChangeSource.Overlay, e.Source);
                Assert.Equal(Start, e.TimestampUtc);
                Assert.Equal(TimeSpan.Zero, e.TimestampUtc.Offset);
            },
            e =>
            {
                Assert.Equal(EmotionalState.Green, e.Previous);
                Assert.Equal(EmotionalState.Red, e.Current);
                Assert.Equal(ChangeSource.Hotkey, e.Source);
                Assert.Equal(Start.AddMinutes(30), e.TimestampUtc);
            });
    }

    [Theory]
    [InlineData(EmotionalState.Green)]
    [InlineData(EmotionalState.Yellow)]
    [InlineData(EmotionalState.Red)]
    public void Selecting_the_active_state_again_does_not_create_a_duplicate(EmotionalState state)
    {
        var service = new EmotionalStateService(new ManualTimeProvider(Start));
        var count = 0;
        service.StateChanged += (_, _) => count++;

        service.TrySetState(state, ChangeSource.Overlay);
        var second = service.TrySetState(state, ChangeSource.Tray);
        var third = service.TrySetState(state, ChangeSource.Hotkey);

        Assert.False(second);
        Assert.False(third);
        Assert.Equal(1, count);
    }

    [Fact]
    public void Setting_neutral_while_neutral_is_ignored()
    {
        var service = new EmotionalStateService(new ManualTimeProvider(Start));
        var raised = false;
        service.StateChanged += (_, _) => raised = true;

        Assert.False(service.TrySetState(EmotionalState.Neutral, ChangeSource.Hotkey));
        Assert.False(raised);
    }

    [Fact]
    public void Can_return_to_neutral_after_a_colored_state()
    {
        var service = new EmotionalStateService(new ManualTimeProvider(Start));
        service.TrySetState(EmotionalState.Yellow, ChangeSource.Overlay);

        Assert.True(service.TrySetState(EmotionalState.Neutral, ChangeSource.Tray));
        Assert.Equal(EmotionalState.Neutral, service.Current);
    }

    [Fact]
    public void Undefined_state_is_rejected()
    {
        var service = new EmotionalStateService(new ManualTimeProvider(Start));
        Assert.Throws<ArgumentOutOfRangeException>(() => service.TrySetState((EmotionalState)42, ChangeSource.Overlay));
    }
}
