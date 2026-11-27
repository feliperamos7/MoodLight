using System.Windows.Interop;
using MoodLight.App.Interop;

namespace MoodLight.App.Infrastructure;

/// <summary>
/// Invisible top-level window that receives WM_HOTKEY, tray callbacks and shell broadcasts
/// (TaskbarCreated). It is a real top-level window instead of a message-only window because
/// message-only windows never receive broadcasts and cannot be made foreground for tray menus.
/// No rendering, no visuals: it costs a single HWND.
/// </summary>
internal sealed class MessageWindow : IDisposable
{
    private readonly HwndSource _source;

    public MessageWindow()
    {
        var parameters = new HwndSourceParameters("MoodLight.MessageWindow")
        {
            WindowStyle = NativeMethods.WS_POPUP,
            ExtendedWindowStyle = NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE,
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
        };
        _source = new HwndSource(parameters);
    }

    public IntPtr Handle => _source.Handle;

    public void AddHook(HwndSourceHook hook) => _source.AddHook(hook);

    public void RemoveHook(HwndSourceHook hook) => _source.RemoveHook(hook);

    public void Dispose() => _source.Dispose();
}
