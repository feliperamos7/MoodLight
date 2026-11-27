namespace MoodLight.Core.Settings;

public enum HotkeyProblem
{
    InvalidGesture,
    DuplicateInApp,
}

public sealed record HotkeyBindingIssue(HotkeyAction Action, string? GestureText, HotkeyProblem Problem);

/// <summary>
/// Turns the textual hotkey settings into gestures, detecting invalid and duplicated combinations
/// before anything is registered with Windows.
/// </summary>
public static class HotkeyConfiguration
{
    public static (IReadOnlyDictionary<HotkeyAction, HotkeyGesture> Bindings, IReadOnlyList<HotkeyBindingIssue> Issues)
        Resolve(IReadOnlyDictionary<HotkeyAction, string?> configured)
    {
        var bindings = new Dictionary<HotkeyAction, HotkeyGesture>();
        var issues = new List<HotkeyBindingIssue>();
        var used = new Dictionary<HotkeyGesture, HotkeyAction>();

        foreach (var action in Enum.GetValues<HotkeyAction>())
        {
            if (!configured.TryGetValue(action, out var text) || string.IsNullOrWhiteSpace(text))
            {
                continue; // disabled on purpose
            }

            if (!HotkeyGesture.TryParse(text, out var gesture))
            {
                issues.Add(new HotkeyBindingIssue(action, text, HotkeyProblem.InvalidGesture));
                continue;
            }

            if (used.ContainsKey(gesture))
            {
                issues.Add(new HotkeyBindingIssue(action, text, HotkeyProblem.DuplicateInApp));
                continue;
            }

            used[gesture] = action;
            bindings[action] = gesture;
        }

        return (bindings, issues);
    }
}
