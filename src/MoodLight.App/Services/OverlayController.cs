using MoodLight.App.ViewModels;
using MoodLight.App.Views;
using MoodLight.Core.Settings;

namespace MoodLight.App.Services;

/// <summary>
/// Owns the overlay window: visibility, interaction modes (interactive / locked / click-through),
/// topmost and position persistence.
/// </summary>
internal sealed class OverlayController : IDisposable
{
    private readonly SettingsService _settings;
    private readonly OverlayViewModel _viewModel;
    private readonly OverlayWindow _window;

    public OverlayController(SettingsService settings, OverlayViewModel viewModel)
    {
        _settings = settings;
        _viewModel = viewModel;

        var overlay = settings.Current.Overlay;
        _viewModel.ApplySettings(overlay);

        _window = new OverlayWindow(viewModel) { Topmost = overlay.AlwaysOnTop };
        _window.SetInitialPosition(overlay.Position);
        _window.PositionCommitted += (_, _) => SavePosition();
        _window.MenuRequested += (_, _) => MenuRequested?.Invoke(this, EventArgs.Empty);

        // Create the HWND now (without showing it) so styles and position are ready before the first frame.
        _ = new System.Windows.Interop.WindowInteropHelper(_window).EnsureHandle();
        _window.SetClickThrough(overlay.IsClickThrough);
    }

    public event EventHandler? MenuRequested;

    public bool IsVisible => _window.IsVisible;
    public bool IsPositionLocked => _settings.Current.Overlay.IsPositionLocked;
    public bool IsClickThrough => _settings.Current.Overlay.IsClickThrough;

    public void Show()
    {
        if (_window.IsVisible) return;
        _window.Show(); // ShowActivated=False + WS_EX_NOACTIVATE: never steals focus.
        _window.EnsureOnScreen();
    }

    public void Hide()
    {
        if (!_window.IsVisible) return;
        _window.Hide();
    }

    public void ToggleVisibility()
    {
        if (_window.IsVisible) Hide();
        else Show();
    }

    public void SetPositionLocked(bool locked)
    {
        _settings.Current.Overlay.IsPositionLocked = locked;
        _viewModel.IsPositionLocked = locked;
        _settings.ScheduleSave();
    }

    public void TogglePositionLock() => SetPositionLocked(!IsPositionLocked);

    public void SetClickThrough(bool enabled)
    {
        _settings.Current.Overlay.IsClickThrough = enabled;
        _window.SetClickThrough(enabled);
        _settings.ScheduleSave();
    }

    public void ToggleClickThrough() => SetClickThrough(!IsClickThrough);

    public void ResetPosition()
    {
        _window.MoveToDefaultPosition();
        SavePosition();
    }

    public void Dispose()
    {
        if (_window.IsLoaded || _window.IsVisible)
        {
            SavePosition();
        }
        _window.Close();
    }

    private void SavePosition()
    {
        _settings.Current.Overlay.Position = _window.GetScreenPosition();
        _settings.ScheduleSave();
    }
}
