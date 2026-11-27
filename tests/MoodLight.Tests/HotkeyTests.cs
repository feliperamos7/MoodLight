using MoodLight.Core.Settings;

namespace MoodLight.Tests;

public class HotkeyGestureTests
{
    [Theory]
    [InlineData("Ctrl+Alt+1", HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x31)]
    [InlineData("ctrl + alt + h", HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x48)]
    [InlineData("Win+Shift+F12", HotkeyModifiers.Windows | HotkeyModifiers.Shift, 0x7B)]
    [InlineData("Control+Num5", HotkeyModifiers.Control, 0x65)]
    public void Parses_valid_gestures(string text, HotkeyModifiers modifiers, int vk)
    {
        Assert.True(HotkeyGesture.TryParse(text, out var gesture));
        Assert.Equal(modifiers, gesture.Modifiers);
        Assert.Equal(vk, gesture.VirtualKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]              // no modifier
    [InlineData("Shift+A")]        // Shift alone would block normal typing
    [InlineData("Ctrl+Ctrl+A")]    // repeated modifier
    [InlineData("Ctrl+Banana")]    // unknown key
    [InlineData("Foo+A")]          // unknown modifier
    [InlineData("Ctrl+Alt+")]
    public void Rejects_invalid_gestures(string? text)
    {
        Assert.False(HotkeyGesture.TryParse(text, out _));
    }

    [Theory]
    [InlineData("Ctrl+Alt+1")]
    [InlineData("Ctrl+Alt+Shift+Win+F5")]
    [InlineData("Alt+Space")]
    public void ToString_round_trips(string text)
    {
        var gesture = HotkeyGesture.Parse(text);
        Assert.Equal(text, gesture.ToString());
        Assert.Equal(gesture, HotkeyGesture.Parse(gesture.ToString()));
    }

    [Fact]
    public void Modifier_values_match_win32_constants()
    {
        // RegisterHotKey: MOD_ALT=1, MOD_CONTROL=2, MOD_SHIFT=4, MOD_WIN=8
        Assert.Equal(1, (int)HotkeyModifiers.Alt);
        Assert.Equal(2, (int)HotkeyModifiers.Control);
        Assert.Equal(4, (int)HotkeyModifiers.Shift);
        Assert.Equal(8, (int)HotkeyModifiers.Windows);
    }
}

public class HotkeyConfigurationTests
{
    [Fact]
    public void Default_hotkeys_are_all_valid_and_unique()
    {
        var (bindings, issues) = HotkeyConfiguration.Resolve(AppSettings.DefaultHotkeys());

        Assert.Empty(issues);
        Assert.Equal(Enum.GetValues<HotkeyAction>().Length, bindings.Count);
        Assert.Equal(HotkeyGesture.Parse("Ctrl+Alt+Shift+1"), bindings[HotkeyAction.SetGreen]);
        Assert.Equal(HotkeyGesture.Parse("Ctrl+Alt+Shift+3"), bindings[HotkeyAction.SetRed]);
    }

    [Fact]
    public void Duplicate_gesture_keeps_the_first_action_and_reports_the_second()
    {
        var config = AppSettings.DefaultHotkeys();
        config[HotkeyAction.SetRed] = "ctrl+alt+shift+1"; // same as SetGreen, different casing

        var (bindings, issues) = HotkeyConfiguration.Resolve(config);

        Assert.True(bindings.ContainsKey(HotkeyAction.SetGreen));
        Assert.False(bindings.ContainsKey(HotkeyAction.SetRed));
        var issue = Assert.Single(issues);
        Assert.Equal(HotkeyAction.SetRed, issue.Action);
        Assert.Equal(HotkeyProblem.DuplicateInApp, issue.Problem);
    }

    [Fact]
    public void Invalid_gesture_is_reported_and_empty_gesture_means_disabled()
    {
        var config = AppSettings.DefaultHotkeys();
        config[HotkeyAction.ToggleOverlay] = "H";
        config[HotkeyAction.ToggleClickThrough] = null;
        config[HotkeyAction.TogglePositionLock] = "  ";

        var (bindings, issues) = HotkeyConfiguration.Resolve(config);

        var issue = Assert.Single(issues);
        Assert.Equal(HotkeyAction.ToggleOverlay, issue.Action);
        Assert.Equal(HotkeyProblem.InvalidGesture, issue.Problem);
        Assert.False(bindings.ContainsKey(HotkeyAction.ToggleClickThrough));
        Assert.False(bindings.ContainsKey(HotkeyAction.TogglePositionLock));
    }
}
