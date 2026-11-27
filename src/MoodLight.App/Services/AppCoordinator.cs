using MoodLight.App.Infrastructure;
using MoodLight.App.Resources;
using MoodLight.Core.Models;
using MoodLight.Core.Services;
using MoodLight.Core.Settings;

namespace MoodLight.App.Services;

/// <summary>
/// Wires the pieces together: emotional state ⇄ overlay, tray icon and global hotkeys.
/// Everything here runs on the UI thread and is event-driven (no timers, no polling).
/// </summary>
internal sealed class AppCoordinator : IDisposable
{
    private readonly SettingsService _settings;
    private readonly EmotionalStateService _state;
    private readonly OverlayController _overlay;
    private readonly MessageWindow _messageWindow;
    private readonly HotkeyService _hotkeys;
    private readonly TrayIconRenderer _iconRenderer;
    private readonly TrayIconService _tray;
    private readonly Action _requestShutdown;

    public AppCoordinator(
        SettingsService settings,
        EmotionalStateService state,
        OverlayController overlay,
        Action requestShutdown)
    {
        _settings = settings;
        _state = state;
        _overlay = overlay;
        _requestShutdown = requestShutdown;

        _messageWindow = new MessageWindow();
        _hotkeys = new HotkeyService(_messageWindow);
        _iconRenderer = new TrayIconRenderer();
        _tray = new TrayIconService(_messageWindow, BuildTrayMenu);

        _state.StateChanged += OnStateChanged;
        _hotkeys.HotkeyPressed += OnHotkeyPressed;
        _overlay.MenuRequested += (_, _) => _tray.ShowMenuAtCursor();
    }

    public void Start()
    {
        _tray.Show(_iconRenderer.GetIcon(_state.Current), Strings.TrayTooltip(_state.Current));

        if (_settings.Current.Overlay.StartVisible)
        {
            _overlay.Show();
        }

        ApplyHotkeys();

        if (_settings.LoadWarning is { } warning)
        {
            _tray.ShowInfo(Strings.AppName, warning);
        }
    }

    /// <summary>Re-registers hotkeys from settings and tells the user which ones are unavailable.</summary>
    public IReadOnlyList<HotkeyFailure> ApplyHotkeys()
    {
        var failures = _hotkeys.Apply(_settings.Current.Hotkeys);
        if (failures.Count > 0)
        {
            _tray.ShowInfo(Strings.HotkeyConflictTitle, Strings.HotkeyConflictMessage(failures));
        }
        return failures;
    }

    /// <summary>Called when a second launch of the app is attempted.</summary>
    public void OnSecondInstance() => _overlay.Show();

    public void Dispose()
    {
        _state.StateChanged -= OnStateChanged;
        _hotkeys.HotkeyPressed -= OnHotkeyPressed;
        _hotkeys.Dispose();
        _tray.Dispose();
        _iconRenderer.Dispose();
        _messageWindow.Dispose();
    }

    private void OnStateChanged(object? sender, EmotionalStateChangedEventArgs e) =>
        _tray.Update(_iconRenderer.GetIcon(e.Current), Strings.TrayTooltip(e.Current));

    private void OnHotkeyPressed(object? sender, HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.SetGreen: _state.TrySetState(EmotionalState.Green, ChangeSource.Hotkey); break;
            case HotkeyAction.SetYellow: _state.TrySetState(EmotionalState.Yellow, ChangeSource.Hotkey); break;
            case HotkeyAction.SetRed: _state.TrySetState(EmotionalState.Red, ChangeSource.Hotkey); break;
            case HotkeyAction.SetNeutral: _state.TrySetState(EmotionalState.Neutral, ChangeSource.Hotkey); break;
            case HotkeyAction.ToggleOverlay: _overlay.ToggleVisibility(); break;
            case HotkeyAction.TogglePositionLock: _overlay.TogglePositionLock(); break;
            case HotkeyAction.ToggleClickThrough: _overlay.ToggleClickThrough(); break;
        }
    }

    private IReadOnlyList<TrayMenuItem> BuildTrayMenu()
    {
        var current = _state.Current;
        var keys = _hotkeys.ActiveBindings;

        string WithHint(string text, HotkeyAction action) =>
            keys.TryGetValue(action, out var gesture) ? $"{text}\t{gesture}" : text;

        TrayMenuItem StateItem(EmotionalState state, HotkeyAction action) => new(
            WithHint(Strings.TrayMenuState(state), action),
            () => _state.TrySetState(state, ChangeSource.Tray),
            IsChecked: current == state);

        return
        [
            StateItem(EmotionalState.Green, HotkeyAction.SetGreen),
            StateItem(EmotionalState.Yellow, HotkeyAction.SetYellow),
            StateItem(EmotionalState.Red, HotkeyAction.SetRed),
            StateItem(EmotionalState.Neutral, HotkeyAction.SetNeutral),
            TrayMenuItem.Separator,
            new(WithHint(_overlay.IsVisible ? Strings.HideOverlay : Strings.ShowOverlay, HotkeyAction.ToggleOverlay),
                _overlay.ToggleVisibility),
            new(WithHint(Strings.LockPosition, HotkeyAction.TogglePositionLock),
                _overlay.TogglePositionLock, IsChecked: _overlay.IsPositionLocked),
            new(WithHint(Strings.ClickThrough, HotkeyAction.ToggleClickThrough),
                _overlay.ToggleClickThrough, IsChecked: _overlay.IsClickThrough),
            new(Strings.ResetPosition, _overlay.ResetPosition),
            TrayMenuItem.Separator,
            new(Strings.Exit, _requestShutdown),
        ];
    }
}
