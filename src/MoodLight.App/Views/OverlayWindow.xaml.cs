using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MoodLight.App.Controls;
using MoodLight.App.Interop;
using MoodLight.App.Resources;
using MoodLight.App.ViewModels;
using MoodLight.Core.Models;
using MoodLight.Core.Settings;

namespace MoodLight.App.Views;

/// <summary>
/// The floating traffic light. Window behavior (no activation, click-through, dragging in physical
/// pixels) is handled here because it is purely view/Win32 plumbing; state lives in the view model.
/// </summary>
public partial class OverlayWindow : Window
{
    private readonly OverlayViewModel _viewModel;
    private IntPtr _hwnd;
    private bool _isClickThrough;
    private ScreenPosition? _initialPosition;

    // Press/drag tracking (physical screen pixels).
    private bool _pressed;
    private bool _dragging;
    private NativeMethods.POINT _pressCursor;
    private NativeMethods.RECT _pressWindow;
    private SignalLight? _pressedLight;

    public OverlayWindow(OverlayViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        ConfigureLight(RedLight, EmotionalState.Red);
        ConfigureLight(YellowLight, EmotionalState.Yellow);
        ConfigureLight(GreenLight, EmotionalState.Green);
        AutomationProperties.SetName(this, Strings.AppName);

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        UpdateCursor();
    }

    /// <summary>Raised after the user finishes dragging the overlay.</summary>
    public event EventHandler? PositionCommitted;

    /// <summary>Raised on right-click so the app can show its menu next to the overlay.</summary>
    public event EventHandler? MenuRequested;

    /// <summary>Sets where the window will open. Must be called before the first Show().</summary>
    public void SetInitialPosition(ScreenPosition? position)
    {
        _initialPosition = position;

        // Fallback in DIPs (primary monitor) used when there is no valid saved position.
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - _viewModel.ViewWidth - 24;
        Top = workArea.Top + (workArea.Height - _viewModel.ViewHeight) / 2;
    }

    public void SetClickThrough(bool enabled)
    {
        _isClickThrough = enabled;
        if (enabled) CancelPress();
        ApplyExtendedStyles();
    }

    public ScreenPosition GetScreenPosition()
    {
        NativeMethods.GetWindowRect(_hwnd, out var rect);
        return new ScreenPosition(rect.Left, rect.Top);
    }

    public void MoveToDefaultPosition()
    {
        if (_hwnd == IntPtr.Zero) return;
        var monitor = NativeMethods.MonitorFromPoint(default, NativeMethods.MONITOR_DEFAULTTOPRIMARY);
        var info = new NativeMethods.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        if (!NativeMethods.GetMonitorInfo(monitor, ref info)) return;

        NativeMethods.GetWindowRect(_hwnd, out var rect);
        var margin = (int)Math.Round(24 * VisualTreeHelper.GetDpi(this).DpiScaleX);
        var x = info.rcWork.Right - rect.Width - margin;
        var y = info.rcWork.Top + (info.rcWork.Height - rect.Height) / 2;
        MoveTo(x, y);
    }

    /// <summary>Brings the overlay back if it ended up outside every monitor (monitor unplugged, resolution change).</summary>
    public void EnsureOnScreen()
    {
        if (_hwnd == IntPtr.Zero) return;
        NativeMethods.GetWindowRect(_hwnd, out var rect);
        var center = new NativeMethods.POINT { X = rect.Left + rect.Width / 2, Y = rect.Top + rect.Height / 2 };
        if (NativeMethods.MonitorFromPoint(center, NativeMethods.MONITOR_DEFAULTTONULL) == IntPtr.Zero)
        {
            MoveToDefaultPosition();
            PositionCommitted?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);
        ApplyExtendedStyles();

        if (_initialPosition is { } saved && IsPointOnAnyMonitor(saved.X + 8, saved.Y + 8))
        {
            MoveTo(saved.X, saved.Y);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        base.OnClosed(e);
    }

    // ---------- Mouse: click a light, or drag the whole overlay ----------

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (_isClickThrough) return;

        _pressedLight = FindLight(e.OriginalSource as DependencyObject);
        NativeMethods.GetCursorPos(out _pressCursor);
        NativeMethods.GetWindowRect(_hwnd, out _pressWindow);
        _pressed = true;
        _dragging = false;
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnPreviewMouseMove(MouseEventArgs e)
    {
        base.OnPreviewMouseMove(e);
        if (!_pressed) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            CancelPress();
            return;
        }

        NativeMethods.GetCursorPos(out var cursor);
        var dx = cursor.X - _pressCursor.X;
        var dy = cursor.Y - _pressCursor.Y;

        if (!_dragging)
        {
            if (_viewModel.IsPositionLocked) return;
            var dpi = VisualTreeHelper.GetDpi(this);
            var thresholdX = SystemParameters.MinimumHorizontalDragDistance * dpi.DpiScaleX;
            var thresholdY = SystemParameters.MinimumVerticalDragDistance * dpi.DpiScaleY;
            if (Math.Abs(dx) < thresholdX && Math.Abs(dy) < thresholdY) return;
            _dragging = true;
        }

        MoveTo(_pressWindow.Left + dx, _pressWindow.Top + dy);
        e.Handled = true;
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        if (!_pressed) return;
        e.Handled = true;

        var wasDragging = _dragging;
        var light = _pressedLight;
        ResetPress();
        ReleaseMouseCapture();

        if (wasDragging)
        {
            PositionCommitted?.Invoke(this, EventArgs.Empty);
            return;
        }

        // A click counts only if released over the same light it started on.
        if (light is not null
            && FindLight(InputHitTest(e.GetPosition(this)) as DependencyObject) == light
            && light.Command?.CanExecute(light.CommandParameter) == true)
        {
            light.Command.Execute(light.CommandParameter);
        }
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_pressed) CancelPress();
    }

    protected override void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseRightButtonUp(e);
        if (_isClickThrough) return;
        e.Handled = true;
        MenuRequested?.Invoke(this, EventArgs.Empty);
    }

    private void CancelPress()
    {
        var wasDragging = _dragging;
        ResetPress();
        if (IsMouseCaptured) ReleaseMouseCapture();
        if (wasDragging) PositionCommitted?.Invoke(this, EventArgs.Empty);
    }

    private void ResetPress()
    {
        _pressed = false;
        _dragging = false;
        _pressedLight = null;
    }

    // ---------- Win32 ----------

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (msg)
        {
            case NativeMethods.WM_MOUSEACTIVATE:
                // Clicking the overlay must never take focus from the app the user is working in.
                handled = true;
                return NativeMethods.MA_NOACTIVATE;

            case NativeMethods.WM_DISPLAYCHANGE:
                Dispatcher.BeginInvoke(EnsureOnScreen);
                break;
        }
        return IntPtr.Zero;
    }

    private void ApplyExtendedStyles()
    {
        if (_hwnd == IntPtr.Zero) return;

        var style = (long)NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE);
        style |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_LAYERED;
        style &= ~(long)NativeMethods.WS_EX_APPWINDOW;
        style = _isClickThrough
            ? style | NativeMethods.WS_EX_TRANSPARENT
            : style & ~(long)NativeMethods.WS_EX_TRANSPARENT;

        NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, (IntPtr)style);
        NativeMethods.SetWindowPos(_hwnd, IntPtr.Zero, 0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER |
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
    }

    private void MoveTo(int x, int y) =>
        NativeMethods.SetWindowPos(_hwnd, IntPtr.Zero, x, y, 0, 0,
            NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER);

    private static bool IsPointOnAnyMonitor(int x, int y) =>
        NativeMethods.MonitorFromPoint(new NativeMethods.POINT { X = x, Y = y }, NativeMethods.MONITOR_DEFAULTTONULL) != IntPtr.Zero;

    // ---------- Helpers ----------

    private static void ConfigureLight(SignalLight light, EmotionalState state)
    {
        var description = Strings.StateDescription(state);
        light.ToolTip = description;
        AutomationProperties.SetName(light, description);
        AutomationProperties.SetHelpText(light, "Clique para registrar este estado.");
    }

    private static SignalLight? FindLight(DependencyObject? element)
    {
        while (element is not null)
        {
            if (element is SignalLight light) return light;
            element = element is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
        }
        return null;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OverlayViewModel.IsPositionLocked)) UpdateCursor();
    }

    private void UpdateCursor() => Body.Cursor = _viewModel.IsPositionLocked ? Cursors.Arrow : Cursors.SizeAll;
}
