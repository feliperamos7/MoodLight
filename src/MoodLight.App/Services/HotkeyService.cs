using System.Runtime.InteropServices;
using MoodLight.App.Infrastructure;
using MoodLight.App.Interop;
using MoodLight.Core.Settings;

namespace MoodLight.App.Services;

public enum HotkeyFailureReason
{
    InvalidGesture,
    DuplicateInApp,
    InUseBySystemOrOtherApp,
}

public sealed record HotkeyFailure(HotkeyAction Action, string? GestureText, HotkeyFailureReason Reason);

/// <summary>
/// Global hotkeys through RegisterHotKey. Windows delivers only the registered combinations
/// (WM_HOTKEY) — no keyboard hook, nothing else typed by the user is ever seen by the app.
/// </summary>
internal sealed class HotkeyService : IDisposable
{
    private const int IdBase = 0x5100;

    private readonly MessageWindow _window;
    private readonly Dictionary<int, HotkeyAction> _registered = [];

    public HotkeyService(MessageWindow window)
    {
        _window = window;
        _window.AddHook(WndProc);
    }

    public event EventHandler<HotkeyAction>? HotkeyPressed;

    /// <summary>Gestures currently active, used to show hints in the tray menu.</summary>
    public IReadOnlyDictionary<HotkeyAction, HotkeyGesture> ActiveBindings { get; private set; } =
        new Dictionary<HotkeyAction, HotkeyGesture>();

    /// <summary>Replaces all registrations with the given configuration.</summary>
    public IReadOnlyList<HotkeyFailure> Apply(IReadOnlyDictionary<HotkeyAction, string?> configured)
    {
        UnregisterAll();

        var (bindings, issues) = HotkeyConfiguration.Resolve(configured);
        var failures = issues
            .Select(i => new HotkeyFailure(
                i.Action,
                i.GestureText,
                i.Problem == HotkeyProblem.DuplicateInApp ? HotkeyFailureReason.DuplicateInApp : HotkeyFailureReason.InvalidGesture))
            .ToList();

        var active = new Dictionary<HotkeyAction, HotkeyGesture>();
        foreach (var (action, gesture) in bindings)
        {
            var id = IdBase + (int)action;
            if (NativeMethods.RegisterHotKey(_window.Handle, id, (uint)gesture.Modifiers | NativeMethods.MOD_NOREPEAT, (uint)gesture.VirtualKey))
            {
                _registered[id] = action;
                active[action] = gesture;
            }
            else
            {
                _ = Marshal.GetLastPInvokeError(); // usually ERROR_HOTKEY_ALREADY_REGISTERED
                failures.Add(new HotkeyFailure(action, gesture.ToString(), HotkeyFailureReason.InUseBySystemOrOtherApp));
            }
        }

        ActiveBindings = active;
        return failures;
    }

    /// <summary>Checks whether a gesture could be registered right now (used by the settings UI).</summary>
    public bool IsAvailable(HotkeyGesture gesture, HotkeyAction? ownedBy = null)
    {
        if (ownedBy is { } owner && ActiveBindings.TryGetValue(owner, out var current) && current == gesture)
        {
            return true;
        }

        const int probeId = IdBase + 0xFF;
        if (!NativeMethods.RegisterHotKey(_window.Handle, probeId, (uint)gesture.Modifiers | NativeMethods.MOD_NOREPEAT, (uint)gesture.VirtualKey))
        {
            return false;
        }
        NativeMethods.UnregisterHotKey(_window.Handle, probeId);
        return true;
    }

    public void Dispose()
    {
        UnregisterAll();
        _window.RemoveHook(WndProc);
    }

    private void UnregisterAll()
    {
        foreach (var id in _registered.Keys)
        {
            NativeMethods.UnregisterHotKey(_window.Handle, id);
        }
        _registered.Clear();
        ActiveBindings = new Dictionary<HotkeyAction, HotkeyGesture>();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && _registered.TryGetValue((int)wParam, out var action))
        {
            handled = true;
            HotkeyPressed?.Invoke(this, action);
        }
        return IntPtr.Zero;
    }
}
